# Ranged Weapons

Each mechanic is tagged with what it needs to work:
- **[XML]**: possible with item XML alone
- **[Lua]**: needs a Lua script
- **[C#]**: needs a C# mod

## Shared systems

- **Methane ignition** [Lua]: Each hull tracks a methane level. When a weapon marked *ignition source* fires in a hull whose methane level is in the flammable range, it starts a fire.
- **Cold soak** [Lua]: A weapon that stays in the sea for a while becomes *cold-soaked*. The effect wears off once the weapon is back inside a hull.
- **Recoil** [Lua]: Heavy weapons push a swimming user backwards.

## Electromagnetic

These are quiet weapons powered by battery cells. Apart from the railgun, none of them are ignition sources.

Shared ammo:
- `ferrous_small` tag: flechettes, nails, rivets, ball bearings and small iron scrap [XML]

### Gauss gun (`gausspistol`)
- Description: *Armed with sixteen electromagnets capable of accelerating small ferrous objects up to 400 m/s.*
- Tooltip: *Fires anything small and ferrous*
- Sidearm, semi-automatic, holds 12 rounds plus a battery cell [XML]
- Has a short charge-up before each shot [XML]
- Improvised scrap deals less damage and spreads more than flechettes [XML]

### Gauss rifle (`gaussrifle`)
- Description: *A higher caliber alternative to the electromagnetic sidearm.*
- Tooltip: *Fires anything small and ferrous*
- Semi-automatic rifle, 30 rounds plus a battery cell [XML]

### Magnetic shotgun (`gaussshotgun`)
- Description: *Effectively launches trash, both loose and canned form.*
- Tooltip: *Fires anything metal\nIncluding itself*
- Accepts any small item tagged `metal` and fires it as a spread of fragments [XML]
- Can be loaded with another magnetic shotgun. That shot destroys the loaded shotgun and makes a large blast [XML]
- Strong recoil [Lua]

### Railgun (`smallrailgun`)
- Description: *Two electrified rails are shorted by a metal slug, launching it forward at high speeds.*
- Tooltip: *Fires slugs*
- Single shot, fires `slug` rounds, charges for 2.5 s, high damage, penetrates multiple targets [XML]
- Each shot wears down the rails by reducing condition. Accuracy drops when condition is low [XML]
- Ignition source [Lua]
- Strong recoil [Lua]

### Rivet driver (`gaussrivetdriver`) — new
- Description: *A construction tool for pinning hull plates. The safety interlock was the first thing to go.*
- Tooltip: *Fires rivets and nails*
- Fully automatic, low damage per rivet, short range, belt of 100 rivets plus a battery cell [XML]
- Rivets that hit a wall repair it slightly [XML]

### Cryo-coil rifle (`cryocoilrifle`) — new
- Description: *Superconducting windings that only reach full power at ambient Titan temperature. Keep it outside, or keep it cold.*
- Tooltip: *Fires anything small and ferrous*
- Precision rifle, 8 rounds plus a battery cell [XML]
- Very high damage when fired in the sea, weak when fired inside a hull [XML]
- Uses cold soak instead of the simple in-sea check, so the rifle stays strong for a while after it is brought inside [Lua]

## Combustion

The cartridges carry their own oxidiser, so these weapons fire anywhere. All of them are ignition sources [Lua].

When cold-soaked, a weapon has a chance to jam, and the chance depends on the weapon [Lua].

Shared ammo:
- `pistolcartridge`: used by the pistol, revolver and antique sidearm [XML]
- `slug`: shared with the railgun [XML]

### Gas-blowback pistol (`pistol`)
- Description: *A gas-blowback pistol; on a moon made of gas?*
- Tooltip: *Fires bullet cartridges*
- Semi-automatic, 10-round magazine [XML]
- Jams often when cold-soaked [Lua]

### Revolver (`revolver`)
- Description: *The classic. Doesn't make it good.*
- Tooltip: *Fires bullet cartridges*
- 6 rounds, loaded one at a time [XML]
- Jams rarely when cold-soaked [Lua]

### Antique sidearm (`oldgun`)
- Description: *Carbon steel, walnut grip, older than the colony. It will shatter in the cold, but so will you.*
- Tooltip: *Fires bullet cartridges*
- 7-round magazine, high sell value [XML]
- When fired in the sea, has a 5% chance to shatter: the gun is destroyed and the user's hand is hurt [XML]

### Conventional rifle (`rifle`)
- Description: *Not the smartest gun to bring to a knife fight.*
- Tooltip: *Fires bullet cartridges*
- Bolt action, 5 rounds, high damage, long range [XML]
- Aim sway increases when a wall is directly in front of the user [Lua]

### Boomstick (`boomstick`)
- Description: *Back from hell*
- Tooltip: *Fires slugs*
- Double barrel, 2 `slug` rounds, very high damage at short range [XML]
- Secondary fire shoots both barrels at once [Lua]
- Strong recoil [Lua]

### Flare pistol (`flaregun`) — new
- Description: *Self-oxidising signal flares. Burns in a nitrogen sky, in a methane sea and, regrettably, in your cabin.*
- Tooltip: *Fires flares*
- Flares burn for 45 s and light a wide area, including in the sea [XML]
- Red flares also show up on sonar [XML]
- A flare that lands inside a hull starts a fire [XML]

## Special

### Atomic delivery system (`davycrockett`)
- Description: *Handheld recoilless rifle capable of firing, among others, miniature nuclear warheads. Is whatever you're doing really worth it?*
- Tooltip: *Fires watermelon rounds*
- Single shot. Ammo: high-explosive, fragmentation, and nuclear watermelon rounds. The nuclear round requires a blueprint [XML]
- Back-blast damages anything directly behind the user [XML]
- Back-blast is an ignition source [Lua]
- Rounds that hit within 30 m don't detonate [Lua]

### Oxidiser projector (`oxprojector`) — new
- Description: *On Earth you bring the fuel. Here the fuel is everywhere; you just bring the oxygen.*
- Tooltip: *Uses liquid oxygen tanks*
- Uses liquid oxygen tanks. Inside a hull it works like a flamethrower and adds oxygen to the room [XML]
- In the sea it sets the methane alight: a cone of burning liquid with very high damage [C#]

### Pneumatic speargun (`nitrogenspeargun`) — new
- Description: *Charged from the atmosphere itself. Titan's sky is ninety-five percent ammunition.*
- Tooltip: *Fires spears*
- Fires reusable spears. A nitrogen charge is good for 8 shots [XML]
- Not affected by cold soak, and not an ignition source
