# Davy Crockpott Item Inventory

Davy Crockpott's Impractical Warfare Expansion (or: How I Learned to Stop Worrying and Love the Bomb) was built for game version 1.2.0.4. This file lists every item, affliction and system in `Davy Crockpott/`, whether it was implemented or only left as a comment.

Status labels:
- **Implemented**: defined in XML that filelist.xml loads.
- **Unloaded**: defined in XML, but filelist.xml does not load the file.
- **Comment only**: a name, a description or a commented-out stub.
- **Empty**: a folder or file with nothing in it.

Quoted blocks are the original in-game descriptions, copied exactly. All recipes use the vanilla fabricator or medical fabricator.

---

## Nuclear materials (Items/materials.xml)

### Cobaltite (`cobaltite`): Implemented
- A mineable ore that spawns as a level resource. It is rare in Europan Ridge and common in the Great Sea and the Hydrothermal Wastes, and needs cutting equipment to detach.
- Deconstructs into cobalt, iron and arsenic. Sulphur is commented out of that list.
- It uses vanilla mineral sprites. TODO: its own sprite and inventory icon.

### Cobalt (`cobalt`): Implemented
- A radioactive material. It glows in water and gives radiation sickness (1 every 5 s) to nearby characters when out of water.
- Recipe: depleted fuel (electrical 40).
- TODO: no radiation while inside a lead pig. Its preferred container (lead pig) is commented out.

### Yellowcake (`yellowcake`): Comment only
- A fully written item that is commented out. Recipe: chlorine + uranium.
- It would be radioactive (strength 3 per second) and use the nuke crate as its preferred container.

### Weapons Grade Uranium (`enricheduranium`): Implemented
- A radioactive material (strength 3 per second out of water).
- Recipe: 10 uranium + 5 chlorine (electrical 40). An alternative recipe from depleted fuel is commented out.
- TODO: stacking it should explode or give off much more radiation. TODO: no radiation while inside a lead pig.

### Weapons Grade Plutonium (`plutonium`): Implemented
- A radioactive material (strength 3 per second out of water).
- Recipe: depleted fuel (electrical 40).
- The same TODOs as uranium: stacking hazard, and lead pig shielding.

### Heavily Enriched Uranium Fuel Rod (`heurod`): Implemented
- Reactor fuel that gives radiation sickness 2 per second within 125 units.
- Recipe: steel + 2 lead + weapons grade uranium. Recycle: weapons grade uranium + a spent rod.
- Deconstructs into steel, lead and weapons grade uranium.
- Like vanilla rods, it holds a `nucleargunbolt`, so it works as ammo for the Project ORION.

### Plutonium Fuel Rod (`plutoniumfuelrod`): Implemented
- The same as the HEU rod, except the radiation is 3 per second and it needs electrical 50.
- Recipe: steel + 2 lead + plutonium.

---

## Storage (Items/Weapons.xml, Items/ParticlePhysics/Items.xml)

### Lead Pig (`leadpig`): Implemented
> Not an actual hog. Lead lined container used to transport radioactive materials.

- A crate that holds one stack of up to 32 small or medium items.
- It doesn't block radiation yet; the radioactive materials have TODOs for this.
- It uses a vanilla container sprite.

### Nuclear Materials Crate (`nukecrate`): Implemented
- A secure crate with 20 slots that needs an ID card to open. It has a custom sprite (`nukecrate.png`).
- It is the cargo container for both nuclear devices and for the Project ORION.

### Penning Trap (`penningtrap`): Implemented
> A device for storing charged particles using electromagnets.

- A throwable powered container.
- One slot takes a mobile battery, which loses 2 condition per second while it powers the trap. Warning beeps play below 20 and below 8 battery health.
- The second slot holds a `chargedparticle`. That item is destroyed if power is lost or the trap takes an impact.
- No `chargedparticle` items exist yet, so the trap has nothing to hold.

### Positron (`positron`): Comment only
- An empty stub under "Begin antimatter". Sprites for a positron, an antiproton, an electron and a muon are in `Items/resources/` and `ParticlePhysics/particles.png`.

### Particle Accelerator: Empty
- `Items/ParticleAccelerator/` is an empty folder.

---

## Nuclear weapons (Items/Weapons.xml)

### Makeshift Nuclear Device (`smallnuke`): Implemented
> Closer to a radiological weapon than a nuclear one, this handcrafted artisanal nuclear terrorist device only barely reaches criticality on detonation; the majority of its nuclear fuel being strewn around as fallout.

- Can be attached with a wrench and fired through its `activate` connection.
- Explosion: range 1000 and 1500 structure damage, plus fire.
- Recipes: FPGA circuit + C4 + titanium-aluminium alloy, plus either weapons grade uranium or plutonium (weapons 70).
- TODO: shrink the explosion and change its settings.

### Thermonuclear Device (`bignuke`): Implemented
> Buy big or go home. This thermonuclear device was made without any love or care for the craft, but its use of the Teller-Ulam design means a highly boosted output with little radioactive fallout.

- When activated, it beeps and detonates 2 s later.
- Explosion: range 3000, 10000 explosion and burn damage, and 1000 radiation sickness, plus an EMP sound, tinnitus and the nuclear aftereffect emitter.
- Recipe: makeshift nuclear device + plutonium + lithium + carbon + titanium-aluminium alloy (weapons 90).
- TODO: change the explosion settings and the recipe.

### Nuclear Bomb (`shipnuke`): Implemented
> Ship mounted megaton nuclear warhead; used for self destruct. Due to game engine limitations, multiple may be required for very large ships.

- Rewiring takes 15 s. On activation it plays a crank sound, then detonates after 10.5 s with range 15000 and 500000 structure damage.
- Because the engine caps how big an explosion can be, it applies the `nukify` affliction to characters within 50000, and radiation sickness to everyone within 1000000.
- TODO: leave it permanently broken instead of removing it.
- The commented-out code includes an aftershock sound.
- Bug: the crank sound path is `%ModDir%/WarheadCrank.ogg`, but the file is in `Items/Warhead/`.

### Heavy Hammer (`nukehammer`): Implemented
- A joke melee weapon that detonates a nuke on use: range 750, with radiation and an EMP. The hammer is consumed.
- Recipe: bike horn or toy hammer + makeshift nuclear device.
- TODO: the explosion size and sound.

### Heavy Hammer, decoy (`decoyhammer`): Implemented
- Looks identical to the nuke hammer but is a plain stun hammer.
- Recipe: bike horn or toy hammer + 3 lead.

### Musket (`musket`): Implemented
> Just as the founding fathers intended.

- A gun that can be secondary-fired with an explosive, a makeshift nuke or a thermonuclear device loaded as a powder charge.
- It holds a musket round, with a subcontainer for flash powder or the charge.
- The thermonuclear-charge explosion is commented out.

### Musket Round (`musketround`): Implemented
- On impact it makes a range-1000 explosion and does 500 explosion damage.

### Underwater Gun (`p11`): Comment only
> This \*highly effective\* underwater sidearm fires rocket propelled fléchettes, although due to a \*minor\* design flaw, the entire barrel assembly must be refabricated in order to reload the weapon.

- A sprite exists: `Items/p11.png`.

### Dead Man's Trigger (`deadmanstrigger`), Remote Trigger (`remotetrigger`), Remote Detonator (`remotedetonator`): Comment only
- Identifiers only.

---

## Davy Crockett (Items/Davy Crockett/Items.xml)

### Carl Gustaf Recoilless Rifle (`grenadelauncher` override): Implemented
> A high caliber portable artillery system, orignally designed for anti-vehicle use. Despite the name, it's still capable of knocking you off your feet.

- Replaces the vanilla grenade launcher with a recoilless launcher that you can wear on your back. Its sprite is custom.
- It fires anything tagged `davycrockettammo` (weapons 60).
- TODO: turn it into a generic rocket launcher that replaces the 40 mm grenade launcher.
- The name and description come from the EnglishText.xml override.

### Davy Crockett Nuclear Round (`davycrockettammo`): Implemented
> 120mm nuclear watermelon; fins included. The lethal radius of this is farther than you can shoot it.

- Explosion: range 1200, 500 explosion and burn damage, 70 radiation sickness, an EMP and the nuclear aftereffect emitter.
- Recipe: steel + plutonium + 2 C4 (weapons 40).

### Davy Crockett Practice Round (`davycrockettpracticeammo`): Implemented
> 120mm practice round filled with Compound N explosive. Useful in a pinch.

- Explosion range 500.
- Recipe: steel + Compound N or volatile Compound N.

### Davy Crockett Dummy Round (`davycrockettdummyammo`): Implemented
> An inert replica of a Davy Crockett round. Looks exactly like the real thing, but contains no explosive materials.

- Does blunt trauma and stun on hit.
- Recipe: steel + lead.

---

## Project ORION (Items/Orion/Items.xml)

### Project ORION (`nucleargun` override): Implemented
> Considered by some to be 'the worst thing ever created by man,' the ORION weapon is the result of cutting the back end off of a nuclear reactor and replacing the radiation shielding with a pistol grip and underbarrel attachment system.
>
> The resultant device creates so much radiation that it can only be operated in (relative) safety from behind multiple layers of depleted fuel. As a side effect, it also produces several megawatts of heat, boiling all water in the area, and causing additional, non-radiation burns.

- Replaces the vanilla talent nuclear gun. It is loaded with any reactor fuel and needs weapons 25 and electrical 45 to use.
- It has two modes:
  - Ranged: a charged shot that also burns and irradiates nearby characters (burn 50, radiation 200 every 0.1 s).
  - Beam: a repair-tool beam that damages walls, does fire damage, and pushes the user backwards.
- Recipe: FPGA circuit + 2 lead + 2 titanium-aluminium alloy + 2 fulgurium. Available in research stores at 90 reputation.
- It has custom sounds: charge, loop, online and sting.
- TODOs: add Cherenkov radiation, and make the loop sound shorter.

### DPU Exosuit (`dpuexosuit`): Comment only
- A depleted uranium exosuit. Name only, with an empty description; the identifier attribute is misspelled as `identifer`.

---

## FO2 (Items/FO2/Items.xml)

### FO2 Producer (`nosmachine`): Implemented, placeholder
> Produces FO2 from fulgurium and oxygen.

- A reskinned vanilla fabricator (500 kW) that links to tanks. It has two containers, with 5 slots and 1 slot.
- No FO2 recipes exist, so it does nothing yet.

### FO2 Storage Tank (`nostank`): Implemented, placeholder
> Stores FO2 for later use

- A reskinned battery: a PowerContainer with capacity 2000 and zero output, plus a 3-slot charging dock.
- It links to `nitrous` and `nosmachine`. It is very vulnerable to explosions (10× multiplier).
- Bug: the main sprite uses the unqualified path `signalcomp.png`.

### FO2 Tank: Comment only
> A bottle of FO2. It's like NO2, but for submarines. Something like that. It gets you high, so who gives a shit.

- The `high` affliction (see Afflictions) was made for this.

### Incendium Preheater: Comment only
> Boosts reactor output at the cost of efficiency.

### Overcharger: Comment only
> Stores a massive amount of energy. On release, overloads the power grid, boosting the submarine to maximum efficiency.

### Psychorium Superengine: Comment only
- Name only, with an empty description.

### Tachyon Drive: Comment only
> Forces the submarine into the future by briefly exceeding the speed of light.

### Hotseat: Comment only
> Travel in style.

### Cassettes: Comment only
- FO2 file: "The Top" by J.Stebbins, plus three unnamed slots.
- Warhead file: "Nuclear Fusion" by ZUN, and "The Final Flash of Existence" by Secret Lab. A `.wav` of the second is in `Items/resources/`.
- All cassette descriptions are empty, and `Items/Music/` is empty.

---

## Chemical and medical (Items/Medical/Items.xml)

### Arsenic (`arsenic`): Implemented
- A poison syringe that causes arsenic poisoning. It's sold at research and city stores.
- It has no recipe; it comes from deconstructing cobaltite.

### Cobaltazine (`cobaltazine`): Implemented
> A radioactive toxin which can cause sudden heart failure.

- Causes cobalt poisoning.
- Recipe: sulphuric acid + cobalt.

### Lewisite (`lewisite`): Implemented
> A violent emetic toxin that reeks of germaniums.

- Causes 100 nausea; its arsenic poisoning is commented out.
- Recipe: sulphuric acid + chlorine + arsenic.

### Anti-Lewisite (`antilewisite`): Implemented
> Anti-emetic and cure for arsenic poisoning.

- Reduces arsenic poisoning and nausea.
- Recipe: lewisite + stabilozine.

### VN Vial (`vnvial`): Implemented, no recipe
> A small glass vial containing Venemous Agent N, a potent nerve agent capable of killing within seconds. When shattered, will release a small amount of VN gas.

- Shatters on impact and releases VN gas: vnpoisoning 40 in range 750, then a lingering emitter.
- Its recipe (sulphuric acid + phosphorus + ethanol) and its deconstruction are commented out.

### VN Payload (`vnbomb`): Implemented, no recipe
> A chemical payload consisting of a small explosive charge packed with Venemous Agent N, a potent nerve agent capable of killing within seconds. When detonated, will release a large amount of VN gas.

- Its recipe (UEX + VN vial) and its deconstruction are commented out.
- TODO: "more".
- Bug: it applies `paralysis` instead of `vnpoisoning`, and it doesn't spawn the lingering emitter.

### Nerve agent emitter (`nerveagentafteremitter`): Implemented, hidden
- A lingering green cloud that applies vnpoisoning 1 per second within 500 for 100 s.

### Atropine (`antiparalysis` override): Implemented
> Anaparalysant and antidote to various nerve agents

- Renames vanilla anaparalysant to Atropine. The same name and description are in EnglishText.xml.
- Recipe: paralyzant + stabilozine.
- It doesn't list vnpoisoning as a treatment, though the autoinjector does.

### Atropine Autoinjector (`antiparalysisautoinjector`): Implemented, no recipe
> A self administerable syringe filled with Atropine, antidote for various nerve agents.

- Gives 40 paralysis resistance and treats VN, but also gives psychosis and nausea.
- Its effects are copied from ethanol, and its comments still mention ethanol.

### Iodine (`iodine`): Comment only
> Chemical element 53. Antiseptic and used in the treatment of radiation poisoning.

### Iodine Autoinjector (`iodineautoinjector`): Comment only
> A self administerable syringe filled with Potassium Iodide, used in the first aid treatment of radiation poisoning.

### Ricin (`ricin`): Comment only
> A highly potent toxen produced from .

- It would be made from plant seeds; the TODO is to pick one.

### Ricin Revolver Round (`ricinrevolverround`): Comment only
- A variant of the revolver round.

### Vial of Anthrax (`anthraxvial`), Anthrax Syringe (`anthraxsyringe`): Comment only
- Names only. TODO: a Europa name.

### Suspicious Package (`suspiciouspackage`), safe variant (`suspiciouspackagesafe`): Comment only
> A small wrapped package containing an unknown white powder.

- Both share this description. One version is real and one is a harmless decoy.

### Respirator (`respirator`), Hazmat Suit (`hazmatsuit`): Comment only
- Identifiers only.

---

## Pneumatic tubes (Items/Tubes/, Lua/Autorun/tubes.lua)

### Pneumatic Tube Station (`tubestation`): Implemented, Lua
- A station with a slot to send a tube cartridge from and a subcontainer to receive one.
- Signals:
  - `address` sets the destination.
  - `activate` sends the cartridge.
  - `address_out` fires when a cartridge arrives.
- Stations link to each other or to interchanges.

### Pneumatic Tube Interchange (`tubecentral`): Implemented
- A routing hub. The Lua script walks links through interchanges to find every reachable station.
- It has a `power` input, but nothing uses it.

### Tube (`tubecartridge`): Implemented
- A carrier that holds one small item. Recipe: 2 plastic.

### Temporary storage (`temp_storage_item`): Implemented, hidden
- Holds the item while it travels.

### Sound effect items (`sfx_send`, `sfx_recieve`, `sfx_error`): Unloaded
- Short-lived items that play the tube sounds.
- SFX.xml isn't in filelist.xml, so the Lua spawns fail.

### Tube transfer script (tubes.lua)
- Needs LuaCs.
- When a station is activated, the script locks the sender and the destination whose station ID matches the address. After about 2.5 s it delivers the cartridge, drops whatever was already in the receive slot, and sends `address_out`.
- It notes a possible race condition when it removes the temporary storage.

### Berilian Cruiseliner Pneumatic
> The original Berilia was one of the largest cargo ships in this branch of the solar system, outclassing even the deep space freighters who supplied its materials. The Cruiseliner is one of the many options available for 2nd Generation Berilia class ships, and at a whopping 35,125 Mks, the Cruiseliner is the most expensive ship in the lineup. Being so, it is considered some of the most prestigous out there.

- A 12–24 crew submarine (Scout class, 35125 Mks).
- It is fitted with 16 tube stations, 2 interchanges and 14 tube cartridges.

---

## Afflictions (Afflictions/Afflictions.xml)

### Nukify (`nukify`): Implemented
- No description. Cause of death: "Evaporated." Self cause of death: "Your molecules were rearranged into their individual elements."
- Spawns an explosion on each character it is applied to, getting around the engine's cap of 15000 on explosion range.

### Radiation poisoning (`radiationpoisoning`): Stub
> This limb has been exposed to a large amount of radiation and is undergoing radiation poisoning.

- A name and description only. TODO: extend the default radiation affliction.
- Note: 1% = 0.1 Sv, and its effects are sped up.

### Arsenic poisoning (`arsenicpoisoning`): Implemented
> Severe poisoning due to elevated levels of arsenic in the body.

- Cause of death: "Died of arsenic poisoning." Self cause of death: "You have died of arsenic poisoning."
- A staged poison: nausea, then stun and organ damage as it worsens. At full strength it has a small chance each second to clear.

### Cobalt poisoning (`cobaltpoisoning`): Implemented
> Severe poisoning due to elevated levels of cobalt in the body.

- Cause of death: "Died of cobalt poisoning." Self cause of death: "You have died of cobalt poisoning."
- Nausea and radiation sickness, with a 5–30% chance to trigger a heart attack.

### VN neurotoxicity (`vnpoisoning`): Implemented
> Lethal poisoning due to neurotoxic buildup of AChE, blocking nerve and muscle function. Untreated, will kill within minutes.

- Cause of death: "Died of VN neurotoxicity." Self cause of death: "You have died of VN neurotoxicity."
- Nausea, paralysis, low oxygen and stun. It costs karma.

### Heart Attack (`sheerheartattack`): Implemented
> A sudden heart attack brought on by cobalt induced cardiomyopathy.

- Cause of death: "Died of a heart attack." Self cause of death: "You have died of heart attack."
- Internal damage with a custom heart icon.

### High (`high`): Implemented
- No description. A screen-distortion debuff modelled on drunk, meant for FO2.

---

## Radiation system (Lua/Autorun/radiation.lua): Comment only
- TODO: the effects of the radiation affliction.
- TODO: radiation sources, falloff from point sources, line-of-sight checks and dose accumulation.

## Particles (Items/Particles.xml): Implemented
- `shockwavelarge`, `underwaterexplosionlarge` and `exhaust`. The Davy Crockett rocket trail uses `exhaust`.
- Bug: filelist.xml references `Items/particles.xml` in lowercase, which won't resolve on Linux.

## Text (EnglishText.xml)
- Renames the grenade launcher to Carl Gustaf Recoilless Rifle and gives it a new description.
- Renames anaparalysant to Atropine and gives it a new description.

## Compatibility patches: Empty
- `Patches/Neurotrauma/` and `Patches/Hazardously Enhanced Reactors/` each contain only an empty filelist.

## Other loose ends
- `Lua/Autorun/main.lua` is empty.
- The texture paths for cobalt, uranium and plutonium are `%ModDir%/CraftingElements1.png`, but the file is in `Items/`.
- `nuclearaftereffectemitter` and `nucleargunbolt` come from vanilla.
- Items with an empty or missing description: cobaltite, cobalt, yellowcake, weapons grade uranium, weapons grade plutonium, both fuel rods, nuclear materials crate, heavy hammer and its decoy, musket round, arsenic, tube station, tube interchange, tube, DPU exosuit, Psychorium Superengine and the cassettes.
