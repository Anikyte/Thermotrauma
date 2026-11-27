# Turrets

Each mechanic is tagged with what it needs to work:
- **[XML]**: possible with item XML alone
- **[Lua]**: needs a Lua script
- **[C#]**: needs a C# mod

## Shared systems

- **Methane ignition** [Lua]: This is the same system as in Ranged.md. When a combustion turret fires, its loader's hull is checked, and if the methane level is in the flammable range the hull catches fire.
- **Breech heater** [Lua]: Combustion turrets draw power for a heater. Without power, they fire at half speed and can jam.
- **Converter heat** [Lua]: Sustained fire from an electromagnetic turret builds heat. Too much heat trips the turret offline until it is repaired.
- **Noise** [XML]: Every turret has a sound range that attracts creatures when it fires.

## Electromagnetic

### Mass driver (`massdriver`)
- Description: *A barrel of superconducting rings fed by a hopper of steel. The cold does the hard part.*
- Tooltip: *Fires anything ferrous*
- Small mount. Rapid fire, medium damage, quiet [XML]
- Ammo: steel hopper, tungsten hopper (armour-piercing), and scrap hopper (made in the deconstructor, weaker, wider spread) [XML]

### Heavy railgun (`heavyrailgun`)
- Description: *The same principle as the handheld model, scaled up until the rails need replacing more often than the crew.*
- Tooltip: *Fires railgun shells*
- Large mount. Long charge, highest kinetic damage, penetrates multiple targets, very loud [XML]
- Ammo: inert, explosive, and canister shells [XML]
- Each shot wears down the rails by reducing condition. They are repaired with a rail set [XML]

### Scrap thrower (`scrapthrower`)
- Description: *The magnetic shotgun's bigger, angrier sibling. Feed it the junk you were going to throw away anyway.*
- Tooltip: *Fires crates of scrap*
- Small mount. Slow, shotgun-style bursts with strong damage at short range [XML]
- Ammo: a fabricated crate of ball bearings [XML]
- Any crate filled with metal items can be fired, and the crate's contents set the damage [Lua]

### Arc lance (`arclance`)
- Description: *The methane won't carry a current, so we bring the wire with us.*
- Tooltip: *Fires tethered harpoons*
- Small mount. Fires a tethered harpoon that can reel in small creatures and salvage [XML]
- Holding fire after a hit sends a high-voltage discharge down the tether, which damages and stuns the target [Lua]

## Combustion

All combustion turrets are ignition sources and use breech heaters [Lua].

### Autocannon (`autocannon`)
- Description: *Belt-fed, heated, and fussy. On a warm day it fires six hundred rounds a minute. Titan doesn't have warm days.*
- Tooltip: *Fires belted cannon rounds*
- Small mount. Fully automatic, low damage per round [XML]
- Ammo: standard, armour-piercing, and tracer belts. Tracer rounds light their path [XML]

### Deck howitzer (`deckhowitzer`)
- Description: *A naval gun from a century that didn't expect to go to space. Shells carry their own oxygen, which is more than can be said for the crew.*
- Tooltip: *Fires howitzer shells*
- Large mount. Slow, long range, very high explosive area damage, shells fall in an arc [XML]
- Ammo: high-explosive and fragmentation shells, plus illumination shells that light a large area for 30 s [XML]
- Each shot is loaded in two stages, a shell and then 1–3 propellant charges. More charges give more range but a higher jam chance [Lua]
- The periscope shows the predicted arc [C#]

## Special

### Torpedo tube (`torpedotube`)
- Description: *Torpedoes on Titan carry only oxidiser. The ocean provides the rest.*
- Tooltip: *Fires torpedoes*
- Large mount. Slow reload, long range [XML]
- Ammo: high-explosive torpedoes, and decoys that draw creatures away [XML]
- Nuclear torpedoes deal huge damage and require a blueprint [XML]
- Torpedoes steer toward the periscope cursor until the wire snaps [Lua]
- A torpedo launched into a gas pocket stops dead [Lua]
- Oxidiser torpedo: the blast ignites the sea, and it is bigger the shorter the run [C#]

### Oxidiser lance (`oxlance`)
- Description: *A hull-mounted oxygen jet. Point it at anything and the sea itself catches fire.*
- Tooltip: *Uses liquid oxygen tanks*
- Small mount. Uses large liquid oxygen tanks [XML]
- A damaged tank leaks oxygen into its room [XML]
- Sets the sea alight in a cone that keeps burning for a few seconds and can damage the sub's own hull [C#]

### Charge rack (`chargerack`)
- Description: *Drops charges downward. In a sea this thin, they sink like stones; plan accordingly.*
- Tooltip: *Drops depth charges*
- Small mount on the underside of the sub. Charges sink quickly [XML]
- Ammo: explosive charges with a proximity fuse [XML]
- Oxidiser charges ignite the surrounding sea [C#]
- The gunner sets the fuse timer, and sonar shows the depth where the charge will detonate [Lua]
