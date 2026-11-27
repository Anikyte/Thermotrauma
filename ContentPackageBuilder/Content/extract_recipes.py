import copy
import os
import re
import sys
import xml.etree.ElementTree as ET
from collections import defaultdict, OrderedDict

CONTENT = "/media/steamy/SteamLibrary/steamapps/common/Barotrauma/Content"
ITEMS = os.path.join(CONTENT, "Items")
TEXTS = os.path.join(CONTENT, "Texts", "English")


def load_texts():
    texts = {}
    files = sorted(f for f in os.listdir(TEXTS) if f.lower().endswith(".xml"))
    # EnglishVanilla.xml is the main source; EnglishVanillaNew.xml holds overrides.
    files.sort(key=lambda f: (f != "EnglishVanilla.xml", f == "EnglishVanillaNew.xml", f))
    for f in files:
        override = f == "EnglishVanillaNew.xml"
        root = ET.parse(os.path.join(TEXTS, f)).getroot()
        for el in root:
            if not isinstance(el.tag, str):
                continue
            key = el.tag.lower()
            val = re.sub(r"\s+", " ", "".join(el.itertext())).strip()
            if override or key not in texts:
                texts[key] = val
    return texts


def top_folder(path):
    parts = os.path.relpath(path, ITEMS).split(os.sep)
    return "(root)" if len(parts) == 1 else parts[0]


def load_items():
    items = OrderedDict()
    for dirpath, dirnames, filenames in os.walk(ITEMS):
        dirnames[:] = sorted(d for d in dirnames if not d.startswith("."))
        for f in sorted(filenames):
            if not f.lower().endswith(".xml"):
                continue
            path = os.path.join(dirpath, f)
            root = ET.parse(path).getroot()
            if root.tag.lower() not in ("items", "override"):
                continue
            for el in top_level_items(root):
                if el.get("identifier"):
                    ident = el.get("identifier").lower()
                    if ident in items:
                        print(f"duplicate identifier {ident}: {path}", file=sys.stderr)
                    items[ident] = (el, path)
    return items


def top_level_items(el):
    for child in el:
        t = child.tag.lower()
        if t == "item":
            yield child
        elif t in ("items", "override"):
            yield from top_level_items(child)


def apply_attr(base_val, new_val):
    if base_val is not None and new_val[:1] in ("*", "+"):
        try:
            b, n = float(base_val), float(new_val[1:])
            r = b * n if new_val[0] == "*" else b + n
            return str(int(r)) if r == int(r) else str(r)
        except ValueError:
            pass
    return new_val


def merge(base, variant):
    """Mimics Barotrauma's variant merge: children matched by tag name + index."""
    for k, v in variant.attrib.items():
        base.set(k, apply_attr(base.get(k), v))
    seen = defaultdict(int)
    for child in variant:
        name = child.tag.lower()
        if name == "clearall":
            for cleared in child:
                for e in [e for e in base if e.tag.lower() == cleared.tag.lower()]:
                    base.remove(e)
            continue
        idx = seen[name]
        seen[name] += 1
        matches = [e for e in base if e.tag.lower() == name]
        if idx < len(matches):
            merge(matches[idx], child)
        else:
            base.append(copy.deepcopy(child))


def resolve(ident, items, cache, stack=()):
    if ident in cache:
        return cache[ident]
    el, _ = items[ident]
    base_id = (el.get("variantof") or "").lower()
    if base_id and base_id in items and base_id not in stack:
        resolved = copy.deepcopy(resolve(base_id, items, cache, stack + (ident,)))
        # Identity attributes are never inherited.
        for k in ("identifier", "variantof"):
            resolved.attrib.pop(k, None)
        merge(resolved, el)
    else:
        resolved = el
    cache[ident] = resolved
    return resolved


def lookup_name(ident, el, raw_el, items, texts, cache):
    key = (el.get("nameidentifier") or ident).lower()
    name = texts.get(f"entityname.{key}")
    if not name and raw_el.get("name"):
        name = raw_el.get("name")
    base_id = (raw_el.get("variantof") or "").lower()
    if not name and base_id in items:
        b = resolve(base_id, items, cache)
        name = lookup_name(base_id, b, items[base_id][0], items, texts, cache)[0]
    return name, key


def lookup_desc(ident, el, raw_el, items, texts, cache):
    key = (el.get("descriptionidentifier") or el.get("nameidentifier") or ident).lower()
    desc = texts.get(f"entitydescription.{key}")
    base_id = (raw_el.get("variantof") or "").lower()
    if not desc and base_id in items:
        b = resolve(base_id, items, cache)
        desc = lookup_desc(base_id, b, items[base_id][0], items, texts, cache)
    return desc


def fmt_amount(a):
    try:
        f = float(a)
        return str(int(f)) if f == int(f) else str(f)
    except (TypeError, ValueError):
        return "1"


def parse_recipes(el, texts):
    recipes = []
    for fab in el:
        if fab.tag.lower() != "fabricate":
            continue
        skills, ingredients = [], OrderedDict()
        for sub in fab:
            t = sub.tag.lower()
            if t == "requiredskill" and sub.get("identifier"):
                skills.append(f"{sub.get('identifier')} {sub.get('level')}")
            elif t == "requireditem":
                amt = int(float(fmt_amount(sub.get("amount", "1"))))
                if sub.get("identifier"):
                    label = sub.get("identifier")
                elif sub.get("tag"):
                    desc = texts.get((sub.get("description") or "").lower())
                    label = f"any [{sub.get('tag')}]" + (f" ({desc})" if desc else "")
                else:
                    continue
                notes = []
                if sub.get("maxcondition") and float(sub.get("maxcondition")) < 1:
                    notes.append(f"condition ≤{int(float(sub.get('maxcondition')) * 100)}%")
                if sub.get("mincondition") and float(sub.get("mincondition")) > 0:
                    notes.append(f"condition ≥{int(float(sub.get('mincondition')) * 100)}%")
                if notes:
                    label += f" ({', '.join(notes)})"
                ingredients[label] = ingredients.get(label, 0) + amt
        if not fab.get("suitablefabricators") and not ingredients:
            continue
        recipes.append({
            "station": fab.get("suitablefabricators") or "(none specified)",
            "amount": fmt_amount(fab.get("amount", "1")),
            "time": fab.get("requiredtime"),
            "money": fab.get("requiredmoney"),
            "recipe_needed": (fab.get("requiresrecipe") or "").lower() == "true",
            "recycle": (fab.get("displayname") or "").lower() == "recycleitem",
            "traitor": (fab.get("hidefornontraitors") or "").lower() == "true",
            "skills": skills,
            "ingredients": ingredients,
        })
    return recipes


def main(out_path):
    texts = load_texts()
    items = load_items()
    cache = {}
    data = defaultdict(list)
    missing_names = []

    for ident, (raw_el, path) in items.items():
        el = resolve(ident, items, cache)
        recipes = parse_recipes(el, texts)
        if not recipes:
            continue
        name, _ = lookup_name(ident, el, raw_el, items, texts, cache)
        desc = lookup_desc(ident, el, raw_el, items, texts, cache)
        if not name:
            missing_names.append(ident)
        data[top_folder(path)].append({
            "identifier": raw_el.get("identifier"),
            "name": name,
            "desc": desc,
            "variantof": raw_el.get("variantof"),
            "file": os.path.relpath(path, ITEMS),
            "recipes": recipes,
        })

    out = [
        "# Barotrauma Item Crafting Recipes",
        "",
        "Every item under `Items/` with a `<Fabricate>` recipe, grouped by top-level folder.",
        "Names and descriptions come from `Texts/English`. Variant items (`variantof`) are",
        "resolved against their base item the same way the game merges them.",
        "",
        "Legend: `any [tag]` = any item with that tag; *blueprint* = recipe must be unlocked first.",
        "",
    ]
    total = 0
    for folder in sorted(data, key=str.lower):
        out += [f"## {folder}", ""]
        for e in sorted(data[folder], key=lambda e: e["identifier"].lower()):
            total += 1
            out.append(f"### {e['name'] or '(no English name)'} — `{e['identifier']}`")
            src = f"Source: `{e['file']}`"
            if e["variantof"]:
                src += f" · variant of `{e['variantof']}`"
            out.append(f"*{src}*")
            out.append("")
            if e["desc"]:
                out.append(f"> {e['desc']}")
                out.append("")
            many = len(e["recipes"]) > 1
            for i, r in enumerate(e["recipes"], 1):
                label = f"Recipe {i}" if many else "Recipe"
                if r["recycle"]:
                    label += " (recycle)"
                extras = []
                if r["amount"] != "1":
                    extras.append(f"yields {r['amount']}")
                if r["time"]:
                    extras.append(f"{fmt_amount(r['time'])}s")
                if r["money"]:
                    extras.append(f"costs {r['money']} mk")
                if r["recipe_needed"]:
                    extras.append("*blueprint*")
                if r["traitor"]:
                    extras.append("traitors only")
                line = f"- **{label}** — Station: `{r['station']}`"
                if extras:
                    line += " · " + " · ".join(extras)
                out.append(line)
                if r["skills"]:
                    out.append(f"  - Skill: {', '.join(r['skills'])}")
                if r["ingredients"]:
                    ing = ", ".join(f"{k} x{v}" if v != 1 else k for k, v in r["ingredients"].items())
                    out.append(f"  - Ingredients: {ing}")
                else:
                    out.append("  - Ingredients: none")
            out.append("")
        out.append("")

    with open(out_path, "w", encoding="utf-8") as f:
        f.write("\n".join(out))
    print(f"items with recipes: {total}", file=sys.stderr)
    print(f"missing English names: {missing_names}", file=sys.stderr)
    print(f"missing descriptions: {sum(1 for v in data.values() for e in v if not e['desc'])}", file=sys.stderr)


if __name__ == "__main__":
    main(sys.argv[1])
