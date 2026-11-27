# Barotrauma Item Crafting Recipes

Every item under `Items/` with a `<Fabricate>` recipe, grouped by top-level folder.
Names and descriptions come from `Texts/English`. Variant items (`variantof`) are
resolved against their base item the same way the game merges them.

Legend: `any [tag]` = any item with that tag; *blueprint* = recipe must be unlocked first.

## Button

### Button — `button`
*Source: `Button/button.xml`*

> Produces a signal that can be used to toggle the state of equipment and doors.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 25
  - Ingredients: fpgacircuit, plastic

### Lever — `lever`
*Source: `Button/button.xml`*

> Produces a constant signal that can be used to change the state of equipment and doors.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 25
  - Ingredients: fpgacircuit, plastic

### Switch — `switch`
*Source: `Button/button.xml`*

> Produces a constant signal that can be used to change the state of equipment and doors.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit, plastic


## Containers

### Artifact Transport Case — `artifacttransportcase`
*Source: `Containers/containers.xml`*

> A case to ease the transportation of alien artifacts.

- **Recipe** — Station: `fabricator` · 30s
  - Ingredients: none


## CreatureLoot

### Calyx Extract — `huskeggs`
*Source: `CreatureLoot/creatureloot.xml`*

> The Velonaceps calyx or "husk parasite" likes to bind itself to calcium, regardless of whether it's inside human bones or neatly packed inside a syringe.

- **Recipe** — Station: `medicalfabricator` · 30s
  - Skill: medical 30
  - Ingredients: huskeggsbasic, calcium


## Diving

### Abyss Diving Suit — `abyssdivingsuit`
*Source: `Diving/divinggear.xml`*

> A heavy suit designed for deep sea exploration. Protects against damage and high pressure all the way down to 6,600 meters, but at a cost of reduced movement speed.

- **Recipe** — Station: `fabricator` · 45s
  - Skill: mechanical 60
  - Ingredients: divingsuit, titaniumaluminiumalloy x2, rubber

### Combat Diving Suit — `combatdivingsuit`
*Source: `Diving/divinggear.xml`*

> An agile, lightweight suit designed for combat. Offers some protection against damage and withstands pressure up to a depth of 5,700 meters.

- **Recipe** — Station: `fabricator` · 45s
  - Skill: mechanical 60
  - Ingredients: divingsuit, ballisticfiber, titaniumaluminiumalloy, rubber

### Diving Mask — `divingmask`
*Source: `Diving/divinggear.xml`*

> Small enough to carry around in case it's needed, but won't protect you from the water pressure in the event of a full-blown hull breach.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: mechanical 25
  - Ingredients: plastic, rubber x2

### Diving Suit — `divingsuit`
*Source: `Diving/divinggear.xml`*

> An atmospheric diving suit capable of withstanding the immense pressure under Europa's crust. Only offers adequate protection up to the depth of 4,000 meters—beyond this point, an Abyss or Combat suit is required.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: mechanical 40
  - Ingredients: titaniumaluminiumalloy, rubber x2

### Underwater Scooter — `underwaterscooter`
*Source: `Diving/divinggear.xml`*

> A battery-powered underwater propulsion device.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: mechanical 30
  - Ingredients: aluminium x2, fpgacircuit, tin x2


## Electricity

### Abs Component — `abscomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the absolute value of the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Acos Component — `acoscomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the angle whose cosine is equal to the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Adder Component — `addercomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the sum of the received signals.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Alarm Buzzer — `alarmbuzzer`
*Source: `Electricity/signalitems.xml`*

> Can be triggered to make a terrible noise.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 30
  - Ingredients: fpgacircuit, tin

### And Component — `andcomponent`
*Source: `Electricity/signalitems.xml`*

> Sends a signal when both inputs receive a signal within a set period of each other.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Asin Component — `asincomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the angle whose sine is equal to the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Atan Component — `atancomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the angle whose tangent is equal to the input. If the "signal_in_x" and "signal_in_y" connections are used, the input is interpreted as a vector and the angle calculated using Atan2.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Battery Cell — `batterycell`
*Source: `Electricity/poweritems.xml`*

> Used as a power source for various handheld devices. Most submarines have several stationary backup batteries with recharge docks for battery cells.

- **Recipe 1** — Station: `fabricator` · 10s
  - Skill: electrical 25
  - Ingredients: zinc x2, lithium
- **Recipe 2** — Station: `vendingmachine` · 1s · costs 210 mk
  - Ingredients: none

### Black Wire — `blackwire`
*Source: `Electricity/signalitems.xml`*

> Connects an output from one piece of equipment to an input on another.

- **Recipe** — Station: `fabricator` · yields 5 · 5s
  - Ingredients: copper, rubber

### Blue Wire — `bluewire`
*Source: `Electricity/signalitems.xml`*

> Connects an output from one piece of equipment to an input on another.

- **Recipe** — Station: `fabricator` · yields 5 · 5s
  - Ingredients: copper, rubber

### Brown Wire — `brownwire`
*Source: `Electricity/signalitems.xml`*

> Connects an output from one piece of equipment to an input on another.

- **Recipe** — Station: `fabricator` · yields 5 · 5s
  - Ingredients: copper, rubber

### Ceil Component — `ceilcomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the smallest integer value that is bigger than or equal to the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Circuit Box — `circuitbox`
*Source: `Electricity/signalitems.xml`*

> Allows creating complex circuits in a compact and portable container.

- **Recipe 1** — Station: `fabricator` · 10s
  - Skill: electrical 35
  - Ingredients: plastic x2, copper x4, tin x4
- **Recipe 2** — Station: `fabricator` · 10s · *blueprint*
  - Skill: electrical 35
  - Ingredients: plastic x2, copper x2, tin x2

### Color Component — `colorcomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs a combined color signal for light control.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Concatenation Component — `concatcomponent`
*Source: `Electricity/signalitems.xml`*

> Joins the inputs together and outputs the joined value (for example, the inputs "mud" and "raptor" would output "mudraptor").

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Cos Component — `coscomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the cosine of the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Delay Component — `delaycomponent`
*Source: `Electricity/signalitems.xml`*

> Delays all received signals for a specific amount of time.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Output Selector Component — `demultiplexercomponent`
*Source: `Electricity/signalitems.xml`*

> A demultiplexer, or demux, component. The input data can be forwarded to one selected output out of multiple output connections.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Divide Component — `dividecomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the divided value of the received signals.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Electrician's Goggles — `electriciansgoggles`
*Source: `Electricity/signalitems.xml`*

> A device that remotely detects and visualizes electrical fields, allowing an engineer to detect power and signals traveling through wires and to read the values of the signals from a device's connection panel.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 50
  - Ingredients: fpgacircuit, plastic

### Emergency Siren — `emergencysiren`
*Source: `Electricity/signalitems.xml`*

> Can be triggered to make a terrible noise.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 30
  - Ingredients: fpgacircuit, steel

### Equals Component — `equalscomponent`
*Source: `Electricity/signalitems.xml`*

> Sends a signal when both inputs receive the same signal.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Factorial Component — `factorialcomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the factorial of the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Floor Component — `floorcomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the greatest integer value that is less than or equal to the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### FPGA Circuit — `fpgacircuit`
*Source: `Electricity/signalitems.xml`*

> Field-programmable gate array—a multipurpose circuit that can be reconfigured for use in a large variety of electrical devices.

- **Recipe 1** — Station: `fabricator` · 5s
  - Skill: electrical 15
  - Ingredients: plastic, copper x2, tin
- **Recipe 2** — Station: `fabricator` · yields 2 · 5s · *blueprint*
  - Skill: electrical 15
  - Ingredients: plastic, copper x2, tin

### Fulgurium Battery Cell — `fulguriumbatterycell`
*Source: `Electricity/poweritems.xml`*

> A battery cell constructed of the rare and poorly understood compound Fulgurium.

- **Recipe** — Station: `fabricator` · 15s
  - Skill: electrical 40
  - Ingredients: fulgurium, zinc x2

### Greater Component — `greatercomponent`
*Source: `Electricity/signalitems.xml`*

> Sends a signal if the value the signal_in1 input is larger than the signal_in2 input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Green Wire — `greenwire`
*Source: `Electricity/signalitems.xml`*

> Connects an output from one piece of equipment to an input on another.

- **Recipe** — Station: `fabricator` · yields 5 · 5s
  - Ingredients: copper, rubber

### Light Component — `lightcomponent`
*Source: `Electricity/signalitems.xml`*

> General purpose lighting. Requires no electrical input.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 20
  - Ingredients: fpgacircuit, phosphorus x2

### Light Component — `lightcomponent90`
*Source: `Electricity/signalitems.xml`*

> General purpose lighting. Requires no electrical input.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 20
  - Ingredients: fpgacircuit, phosphorus x2

### Light Component — `lightcomponentround`
*Source: `Electricity/signalitems.xml`*

> General purpose lighting. Requires no electrical input.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 20
  - Ingredients: fpgacircuit, phosphorus x2

### Memory Component — `memorycomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs a stored value that can be updated from other sources. Use the signal_in connection to set the stored value, and the signal_store input to toggle whether the received signals should be stored.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Modulo Component — `modulocomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the remainder when the input is divided by a specific number.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Motion Detector — `motiondetector`
*Source: `Electricity/signalitems.xml`*

> Sends out a signal when it detects movement.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 30
  - Ingredients: fpgacircuit, silicon

### Input Selector Component — `multiplexercomponent`
*Source: `Electricity/signalitems.xml`*

> A multiplexer, or mux, component. The input data can be forwarded from one selected input out of multiple input connections.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Multiply Component — `multiplycomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the product of the received signals.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Not Component — `notcomponent`
*Source: `Electricity/signalitems.xml`*

> Turns any non-zero incoming signal into 0. Turns 0 into 1.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Orange Wire — `orangewire`
*Source: `Electricity/signalitems.xml`*

> Connects an output from one piece of equipment to an input on another.

- **Recipe** — Station: `fabricator` · yields 5 · 5s
  - Ingredients: copper, rubber

### Or Component — `orcomponent`
*Source: `Electricity/signalitems.xml`*

> Sends a signal if either of the inputs receives a signal.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Oscillator Component — `oscillator`
*Source: `Electricity/signalitems.xml`*

> Sends out a periodic, oscillating signal.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Oxygen Detector — `oxygendetector`
*Source: `Electricity/signalitems.xml`*

> Sends out a value between 0-100 depending on the quality of the surrounding air.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 30
  - Ingredients: fpgacircuit, silicon

### Exponentiation Component — `powcomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the input raised to a given power.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Red Wire — `redwire`
*Source: `Electricity/signalitems.xml`*

> Connects an output from one piece of equipment to an input on another.

- **Recipe** — Station: `fabricator` · yields 5 · 5s
  - Ingredients: copper, rubber

### RegEx Find Component — `regexcomponent`
*Source: `Electricity/signalitems.xml`*

> Sends a signal if the received signal matches a specific regular expression pattern.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Relay Component — `relaycomponent`
*Source: `Electricity/signalitems.xml`*

> When switched on, forwards all received signals from the input connections to the outputs.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Round Component — `roundcomponent`
*Source: `Electricity/signalitems.xml`*

> Rounds a numerical input to the nearest integer value.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Signal Check Component — `signalcheckcomponent`
*Source: `Electricity/signalitems.xml`*

> Sends a signal when a signal matching a specific value is received.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Sin Component — `sincomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the sine of the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Smoke Detector — `smokedetector`
*Source: `Electricity/signalitems.xml`*

> Sends out a signal when it senses smoke.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 30
  - Ingredients: fpgacircuit, silicon

### Square Root Component — `squarerootcomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the square root of the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Subtract Component — `subtractcomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the subtracted value of the received signals.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Tan Component — `tancomponent`
*Source: `Electricity/signalitems.xml`*

> Outputs the tangent of the input.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Terminal — `terminal`
*Source: `Electricity/signalitems.xml`*

> Outputs a user-submitted string.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: electrical 50
  - Ingredients: fpgacircuit, tin, silicon

### Water Detector — `waterdetector`
*Source: `Electricity/signalitems.xml`*

> Sends out a signal when the detector is submerged.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: electrical 30
  - Ingredients: fpgacircuit, silicon

### Wifi Component — `wificomponent`
*Source: `Electricity/signalitems.xml`*

> Allows remote communication between other wifi components that are using the same channel.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit

### Xor Component — `xorcomponent`
*Source: `Electricity/signalitems.xml`*

> Sends a signal if either of the inputs, but not both, receives a signal.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: fpgacircuit


## Gardening

### Pomegrenade — `creepingorange`
*Source: `Gardening/plantproducts.xml`*

> A tasty fruit. Its processed juice has minor healing properties.

- **Recipe** — Station: `vendingmachine` · 1s · costs 30 mk
  - Ingredients: none

### Fertilizer — `fertilizer`
*Source: `Gardening/gardeningtools.xml`*

> Carefully tended Europan soil guaranteed to give your plant the best living conditions.

- **Recipe** — Station: `fabricator` · 45s
  - Skill: electrical 20
  - Ingredients: uranium, carbon, saltvineseed

### Seed Bag — `seedbag`
*Source: `Gardening/gardeningtools.xml`*

> Can store a wide variety of seeds.

- **Recipe** — Station: `fabricator` · 25s
  - Skill: electrical 15
  - Ingredients: organicfiber x2

### Small Planter Box — `smallplanter`
*Source: `Gardening/gardeningtools.xml`*

> Suitable for most Europan plantlife while small enough to be transported around by hand.

- **Recipe** — Station: `fabricator` · 45s
  - Skill: mechanical 20
  - Ingredients: steel x2, plastic

### Watering Can — `wateringcan`
*Source: `Gardening/gardeningtools.xml`*

> Keeps your plants happy and alive.

- **Recipe** — Station: `fabricator` · 35s
  - Skill: mechanical 20
  - Ingredients: steel x2, plastic


## Genetic

### Gene Splicer — `genesplicer`
*Source: `Genetic/genetic.xml`*

> A device used to splice alien genes into a human. Equip the splicer in the health interface and insert genetic materials into the splicer to activate the genes. Once spliced onto a living subject, genetic material can still be removed.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: medical 50
  - Ingredients: plastic, fpgacircuit x2, rubber x2, silicon x2


## Jobgear

### 40mm Acid Grenade — `40mmchemgrenade`
*Source: `Jobgear/Medic/medic_talent_items.xml`*

> Ammunition for grenade launcher. Filled with acid, causing acid burns when it explodes.

- **Recipe** — Station: `fabricator` · 10s · *blueprint*
  - Skill: weapons 30
  - Ingredients: iron, sulphuricacid, phosphorus

### Advanced Gene Splicer — `advancedgenesplicer`
*Source: `Jobgear/Medic/medic_talent_items.xml` · variant of `genesplicer`*

> A more advanced form of the gene splicer, capable of activating two types of genetic materials at the same time.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: medical 60
  - Ingredients: fulgurium, fpgacircuit x2, rubber x2, silicon x2

### Advanced Syringe Gun — `advancedsyringegun`
*Source: `Jobgear/Medic/medic_talent_items.xml` · variant of `syringegun`*

> Launches syrettes containing drugs or poisons. Has a higher capacity and integrated health scanner.

- **Recipe** — Station: `fabricator` · 10s · *blueprint*
  - Skill: medical 50
  - Ingredients: titaniumaluminiumalloy, aluminium, plastic x2

### Arc Emitter — `arcemitter`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> A handheld weapon based on electric discharge coil technology. Fires a high-voltage electrical arc.

- **Recipe** — Station: `fabricator` · 75s · *blueprint*
  - Skill: electrical 65
  - Ingredients: fulgurium x2, titaniumaluminiumalloy x3, copper

### Assault Rifle — `assaultrifle`
*Source: `Jobgear/Security/securityofficer_talent_items.xml`*

> An assault rifle chambering 6.8mm cartridges. Though banned by the Coalition, the schematics for these rifles are still passed around Europa as they present a premier option for submarine defense, or as the Separatists would prefer, societal revolution.

- **Recipe** — Station: `fabricator` · 75s · *blueprint*
  - Skill: weapons 65
  - Ingredients: physicorium x2, titaniumaluminiumalloy x3, rubber

### Assault Rifle Magazine — `assaultriflemagazine`
*Source: `Jobgear/Security/securityofficer_talent_items.xml`*

> A magazine designed for holding 6.8mm cartridges.

- **Recipe 1** — Station: `fabricator` · 35s · *blueprint*
  - Skill: weapons 40
  - Ingredients: magnesium, any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.), steel
- **Recipe 2 (recycle)** — Station: `fabricator` · 35s · *blueprint*
  - Skill: weapons 40
  - Ingredients: magnesium, any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.), assaultriflemagazine (condition ≤10%)

### Auto-Injector Headset — `autoinjectorheadset`
*Source: `Jobgear/Medic/medic_talent_items.xml`*

> A modifed headset utilizing an integrated battery, capable of injecting medicine placed within once the user's vitals drop to a certain level.

- **Recipe** — Station: `fabricator` · 10s · *blueprint*
  - Skill: mechanical 30
  - Ingredients: plastic, fpgacircuit

### Autoshotgun — `autoshotgun`
*Source: `Jobgear/Security/securityofficer_talent_items.xml`*

> A roughly engineered automatic shotgun with a vast ammo capacity. Its size and heft makes it a bit cumbersome to lug around.

- **Recipe** — Station: `fabricator` · 65s · *blueprint*
  - Skill: weapons 55
  - Ingredients: ballisticfiber, physicorium x2, titaniumaluminiumalloy x2

### Ballistic Helmet — `ballistichelmet1`
*Source: `Jobgear/Security/securityofficer_gear.xml`*

> While the helmet won't offer adequate protection against most of the inhabitants of the subsurface ocean, it can be extremely useful if there are traitors on board.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 30
  - Ingredients: ballisticfiber x2

### Gunner's Helmet — `ballistichelmet2`
*Source: `Jobgear/Security/securityofficer_gear.xml`*

> A bit lighter than a regular ballistic helmet; designed not to get in the way when one is operating a periscope.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 30
  - Ingredients: ballisticfiber x2

### Riot Helmet — `ballistichelmet3`
*Source: `Jobgear/Security/securityofficer_gear.xml`*

> Designed for crowd control but equally useful against alien invaders.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 30
  - Ingredients: ballisticfiber x2

### Bandolier — `bandolier`
*Source: `Jobgear/Security/securityofficer_talent_items.xml`*

> A light combat rig, capable of carrying ammunition and other useful items. Thanks to improved ergonomics, increases combat effectiveness with ranged weapons and turrets.

- **Recipe** — Station: `fabricator` · 25s · *blueprint*
  - Skill: weapons 35
  - Ingredients: ballisticfiber x2, plastic

### Boarding Axe — `boardingaxe`
*Source: `Jobgear/Security/securityofficer_talent_items.xml`*

> A hand axe, meant to be wielded with both hands.

- **Recipe** — Station: `fabricator` · 25s · *blueprint*
  - Skill: weapons 40
  - Ingredients: titaniumaluminiumalloy x2

### Body Armor — `bodyarmor`
*Source: `Jobgear/Security/securityofficer_gear.xml`*

> While the body armor won't offer adequate protection against most of the inhabitants of the subsurface ocean, it can be extremely useful if there are traitors on board.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: weapons 40
  - Ingredients: ballisticfiber x3

### Cargo Scooter — `cargoscooter`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> An underwater scooter special-made to transport material underwater. While the scooter is too large to be stored in one's inventory, its inherent buoyancy means the scooter will stay where you leave it.

- **Recipe** — Station: `fabricator` · 30s · *blueprint*
  - Skill: mechanical 30
  - Ingredients: underwaterscooter, titaniumaluminiumalloy x2

### Ceremonial Sword — `ceremonialsword`
*Source: `Jobgear/Assistant/assistant_talent_items.xml`*

> A sharp sword to commemorate graduating. It takes varied skills to use it to it's highest potential.

- **Recipe** — Station: `fabricator` · 30s · *blueprint*
  - Skill: weapons 40
  - Ingredients: titaniumaluminiumalloy x2

### Acid Grenade — `chemgrenade`
*Source: `Jobgear/Medic/medic_talent_items.xml`*

> A grenade filled with acid, causing acid burns when it explodes.

- **Recipe** — Station: `fabricator` · yields 2 · 20s · *blueprint*
  - Skill: weapons 40
  - Ingredients: iron x2, sulphuricacid

### Cigar — `cigar`
*Source: `Jobgear/Captain/captain_talent_items.xml`*

> A submariner's life is mentally taxing, but perhaps this exquisitely crafted cigar can help you soothe your nerves a bit.

- **Recipe** — Station: `fabricator` · 5s · *blueprint*
  - Ingredients: pipetobacco

### Clown Crate — `clowncrate`
*Source: `Jobgear/Clown/clown.xml`*

> A crate large enough to fit a prankster inside.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Ingredients: metalcrate, redpaint, rubber

### Clown Diving Mask — `clowndivingmask`
*Source: `Jobgear/Assistant/assistant_talent_items.xml` · variant of `divingmask`*

> A clown mask combined with a diving mask, allowing the user to both clown around and breathe underwater.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: mechanical 25
  - Ingredients: plastic, rubber x2
- **Recipe 2** — Station: `fabricator` · 10s · *blueprint*
  - Ingredients: clownmask, divingmask

### Funbringer 3000 — `clownexosuit`
*Source: `Jobgear/Clown/clown.xml`*

> The clowning achievement of Honkmotherian technology: a nuclear-powered exosuit equipped with weapons of mass pranking.

- **Recipe** — Station: `fabricator` · 45s · *blueprint*
  - Skill: mechanical 60
  - Ingredients: clownsuitunique, titaniumaluminiumalloy x10, banana x16

### Depleted Fuel Coilgun Ammunition Box — `coilgunammoboxdepletedfuel`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> A heavy box of depleted fuel ammunition for the coilgun. Along with increased penetration, the ammo has been special-made to also inflict radiation sickness on the target.

- **Recipe 1** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 40
  - Ingredients: depletedfuel x2, any [munition_jacket] (Munition jacket material. Softer metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s · *blueprint*
  - Skill: weapons 30
  - Ingredients: depletedfuel x2, any [munition_jacket] (Munition jacket material. Softer metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Combat Stimulant — `combatstimulantsyringe`
*Source: `Jobgear/Medic/medic_talent_items.xml`*

> A highly advanced stimulant that makes the user rapidly recover from physical injuries and bloodloss.

- **Recipe** — Station: `medicalfabricator` · 55s · *blueprint*
  - Skill: medical 40
  - Ingredients: adrenaline x2, antidama1

### Dementonite Crowbar — `crowbardementonite`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml` · variant of `crowbar`*

> Fabricated from the poorly understood alien material dementonite. Holding it evokes a strange sense of unease.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: mechanical 30
  - Ingredients: iron x2

### Hardened Crowbar — `crowbarhardened`
*Source: `Jobgear/Engineer/engineer_talent_items.xml` · variant of `crowbar`*

> A crowbar that has gone through a process of hardening using depleted fuel. The strengthened material makes it easier to pry open doors and bash open heads.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: mechanical 30
  - Ingredients: depletedfuel x2, crowbar

### Dementonite Cymbals — `cymbals`
*Source: `Jobgear/Clown/clown.xml`*

> A pair of cymbals used in Honkmotherian meditation practices. The unique acoustic properties of dementonite give the cymbals a very distinctive and obscenely loud sound that can be extremely disorientating to the uninitiated.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: mechanical 50
  - Ingredients: copper x4

### Defense Bot Ammunition Rounds — `defensebotammobox`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> Ammunition rounds for Defense Bot

- **Recipe 1** — Station: `fabricator` · 25s · *blueprint*
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [munition_jacket] (Munition jacket material. Softer metals.), aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s · *blueprint*
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [munition_jacket] (Munition jacket material. Softer metals.), any [defensebotammo] (Ammunition rounds for Defense Bot) (condition ≤10%)

### Defense Bot — `defensebotspawner`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> Build a deadly machine to look after you.

- **Recipe** — Station: `fabricator` · 35s · *blueprint*
  - Skill: electrical 40, mechanical 65
  - Ingredients: fpgacircuit, titaniumaluminiumalloy x2, smg

### Depleted Fuel — `depletedfuel`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> A heavy, hard material derived from processing a spent fuel rod. Can be further fabricated into tools and munitions.

- **Recipe 1** — Station: `fabricator` · 15s · *blueprint*
  - Skill: electrical 35
  - Ingredients: fuelrod (condition ≤10%), steel
- **Recipe 2** — Station: `fabricator` · 15s · *blueprint*
  - Skill: electrical 35
  - Ingredients: thoriumfuelrod (condition ≤10%), steel
- **Recipe 3** — Station: `fabricator` · yields 2 · 25s · *blueprint*
  - Skill: electrical 35
  - Ingredients: fulguriumfuelrod (condition ≤10%), steel
- **Recipe 4** — Station: `fabricator` · yields 2 · 25s · *blueprint*
  - Skill: electrical 35
  - Ingredients: fulguriumfuelrodvolatile (condition ≤10%), steel

### Dementonite Diving Knife — `divingknifedementonite`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml` · variant of `divingknife`*

> Fabricated from the poorly understood alien material dementonite. Holding it evokes a strange sense of unease.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: weapons 30
  - Ingredients: iron x2

### Hardened Diving Knife — `divingknifehardened`
*Source: `Jobgear/Engineer/engineer_talent_items.xml` · variant of `divingknife`*

> A diving knife that has gone through a process of hardening using depleted fuel. The strengthened material allows for deeper slashes and stabs.

- **Recipe** — Station: `fabricator` · 10s · *blueprint*
  - Skill: weapons 30
  - Ingredients: depletedfuel x2, divingknife

### Endocrine Booster — `endocrinebooster`
*Source: `Jobgear/Medic/medic_talent_items.xml`*

> This medical contraption, when used, bestows the user with permanent performance enhancement.

- **Recipe** — Station: `medicalfabricator` · 50s · *blueprint*
  - Skill: medical 90
  - Ingredients: sulphuriteshard x2, paralyxis x2, deusizine

### Europabrew — `europabrew`
*Source: `Jobgear/Medic/medic_talent_items.xml`*

> A double-edged chemical brew. While it activates the immune system to neutralize poisons, it also significantly weakens the target, making them more susceptible to all damage types, as well as husk infection.

- **Recipe** — Station: `medicalfabricator` · 10s · *blueprint*
  - Skill: medical 30
  - Ingredients: alienblood, calcium

### Exosuit — `exosuit`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> A heavy powered suit originally designed for underwater construction work. Well-armored and capable of carrying substantial loads.

- **Recipe** — Station: `fabricator` · 45s · *blueprint*
  - Skill: mechanical 60
  - Ingredients: titaniumaluminiumalloy x4, rubber x3

### Fixfoam Grenade — `fixfoamgrenade`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> Emits a cloud of chemical sealant that quickly seals off leaks.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: mechanical 35
  - Ingredients: steel, sodium, phosphorus

### Volatile Fulgurium Fuel Rod — `fulguriumfuelrodvolatile`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> A Fulgurium fuel rod that has been further refined to supply power for much longer than normal. However, its radiation shielding can only partially limit the emitted ambient radiation, so the rod must be handled with care.

- **Recipe 1** — Station: `fabricator` · 25s · *blueprint*
  - Skill: electrical 70
  - Ingredients: steel, lead x2, fulgurium, thorium
- **Recipe 2 (recycle)** — Station: `fabricator` · 10s · *blueprint*
  - Skill: electrical 70
  - Ingredients: fulgurium, thorium, fulguriumfuelrodvolatile (condition ≤10%)

### Handcannon — `handcannon`
*Source: `Jobgear/Captain/captain_talent_items.xml`*

> A humongous beast of a revolver, designed to better deal with the large alien threats on Europa than typical firearms.

- **Recipe** — Station: `fabricator` · 70s · *blueprint*
  - Skill: weapons 60
  - Ingredients: titaniumaluminiumalloy x3, physicorium

### Handcannon Round — `handcannonround`
*Source: `Jobgear/Captain/captain_talent_items.xml`*

> An exceedingly large .61 revolver round. The unique alloy of materials allows for high penetration and stopping power.

- **Recipe** — Station: `fabricator` · yields 6 · 20s · *blueprint*
  - Skill: weapons 45
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.)

### Handcuffs — `handcuffs`
*Source: `Jobgear/Security/securityofficer_gear.xml`*

> Useful for restraining problem players.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: weapons 20
  - Ingredients: steel

### Handheld Electrical Monitor — `handheldelectricalmonitor`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> A small handheld device that gives the user remote access to information regarding the ship's electrical systems.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: electrical 25
  - Ingredients: fpgacircuit, plastic

### Handheld Itemfinder — `handhelditemfinder`
*Source: `Jobgear/Assistant/assistant_talent_items.xml`*

> A small handheld device with a screen, capable of easily finding items within the submarine.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: mechanical 20, electrical 20
  - Ingredients: fpgacircuit, plastic

### Handheld Status Monitor — `handheldstatusmonitor`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> A small handheld device with a screen displaying the current status of the ship, informing the user of any breaches remotely.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: mechanical 30
  - Ingredients: fpgacircuit, plastic

### Headset — `headset`
*Source: `Jobgear/misc.xml`*

> Allows remote communication among the crew.

- **Recipe** — Station: `fabricator` · 10s
  - Ingredients: silicon, copper

### Health Scanner HUD — `healthscanner`
*Source: `Jobgear/Medic/medic_gear.xml`*

> A heads-up display that shows information about the vital signs and status of nearby humans.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 30, medical 50
  - Ingredients: fpgacircuit, plastic

### Heavy Wrench — `heavywrench`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml` · variant of `wrench`*

> A large and heavy titanium wrench. Can only be properly swung by very burly mechanics.

- **Recipe** — Station: `fabricator` · 10s · *blueprint*
  - Skill: mechanical 20
  - Ingredients: titanium x2, steel

### Iron Helmet — `ironhelmet`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> A very simple and very heavy helmet that covers the entire face.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 20, mechanical 20
  - Ingredients: iron x4

### Makeshift Armor — `makeshiftarmor`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> A bulky and unwieldy set of iron plates, fashioned into something that resembles armor.

- **Recipe** — Station: `fabricator` · 30s · *blueprint*
  - Skill: weapons 20, mechanical 20
  - Ingredients: organicfiber x2, iron x6

### Makeshift Shelves — `makeshiftshelf`
*Source: `Jobgear/Assistant/assistant_talent_items.xml`*

> Crate storage shelves that can be manually installed on a submarine.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: mechanical 20, electrical 20
  - Ingredients: steel x4, iron x6

### Rapid Fissile Accelerator — `nucleargun`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> A prototype energy weapon built using the unique alien materials on Europa. The weapon induces a type of fission reaction at the end of the barrel, and releases it in a powerful beam once it is too violent to contain.

- **Recipe** — Station: `fabricator` · 70s · *blueprint*
  - Skill: electrical 65
  - Ingredients: fpgacircuit, lead x2, titaniumaluminiumalloy x2, fulgurium x2

### Petraptor egg — `petraptoregg`
*Source: `Jobgear/Assistant/assistant_talent_items.xml`*

> A slimy, pulsating mudraptor egg. Hard to believe that this one is friendly. Drop it on the floor and feed it with saline, maybe?

- **Recipe** — Station: `medicalfabricator` · 10s · *blueprint*
  - Ingredients: none

### Portable Pump — `portablepump`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> A small battery-powered pump that can be installed on walls. Pumps out water very fast, but consumes a lot of power.

- **Recipe** — Station: `fabricator` · 30s · *blueprint*
  - Skill: mechanical 50
  - Ingredients: dementonite x2, steel x2, fpgacircuit

### Pressure Stabilizer — `pressurestabilizer`
*Source: `Jobgear/Medic/medic_talent_items.xml`*

> A special drug that gives the user an immunity to pressure and removes their need for oxygen for a short duration.

- **Recipe** — Station: `medicalfabricator` · 20s · *blueprint*
  - Skill: medical 40
  - Ingredients: liquidoxygenite x2, stabilozine

### PUCS — `pucs`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> The Protective Universal Crisis Suit, or PUCS for short, bestows its user with immense resistances to environmental hazards such as radiation and fire. The built-in air-filtration system allows the suit to utilize hull oxygen when possible, and the built-in computer injects the user with whatever medicine is placed inside the suit. Withstands pressure up to a depth of 6,200 meters.

- **Recipe** — Station: `fabricator` · 80s · *blueprint*
  - Skill: electrical 60
  - Ingredients: combatdivingsuit, lead, physicorium

### Reactor PDA — `reactorpda`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> A handheld device that can be used to remotely control the submarine's reactor.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: electrical 30
  - Ingredients: fpgacircuit, plastic

### Multi-tool — `repairpack`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> A makeshift multi-tool, capable of quickly correcting both mechanical and electrical problems.

- **Recipe** — Station: `fabricator` · 10s · *blueprint*
  - Skill: mechanical 40
  - Ingredients: copper, silicon, tin

### Depleted Fuel Revolver Round — `revolverrounddepletedfuel`
*Source: `Jobgear/Engineer/engineer_talent_items.xml` · variant of `revolverround`*

> A .38 round for the revolver, fashioned out of depleted fuel. Along with increased penetration, the ammo has been special-made to also inflict radiation sickness on the target.

- **Recipe** — Station: `fabricator` · yields 12 · 20s · *blueprint*
  - Skill: weapons 30, electrical 30
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), depletedfuel, any [munition_jacket] (Munition jacket material. Softer metals.)

### Riot Shield — `riotshield`
*Source: `Jobgear/Security/securityofficer_talent_items.xml`*

> Blocks projectiles and prevents creatures or people from passing.

- **Recipe 1** — Station: `fabricator` · 10s · *blueprint*
  - Skill: weapons 30
  - Ingredients: steel x2, plastic x3
- **Recipe 2 (recycle)** — Station: `fabricator` · 5s · *blueprint*
  - Ingredients: riotshield (condition ≤90%), steel, plastic

### Safety Harness — `safetyharness`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> A special harness made to reduce workplace related injuries incurred on Europan submarines. The harness also dampens the effects of rushing water, stabilizing the user in the event of a hull breach.

- **Recipe** — Station: `fabricator` · 30s · *blueprint*
  - Skill: mechanical 25
  - Ingredients: rubber x2, steel, organicfiber x2

### Scrap Cannon — `scrapcannon`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml`*

> A battery-powered makeshift weapon that fires metal shrapnel. Wildly inaccurate, but not too picky when it comes to ammo—most pieces of dense metals will do.

- **Recipe** — Station: `fabricator` · 70s · *blueprint*
  - Skill: mechanical 65
  - Ingredients: fpgacircuit, lead x2, titaniumaluminiumalloy x3

### Dementonite Screwdriver — `screwdriverdementonite`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml` · variant of `screwdriver`*

> Fabricated from the poorly understood alien material dementonite. Holding it evokes a strange sense of unease.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 20
  - Ingredients: iron x2

### Hardened Screwdriver — `screwdriverhardened`
*Source: `Jobgear/Engineer/engineer_talent_items.xml` · variant of `screwdriver`*

> A screwdriver that has gone through a process of hardening using depleted fuel. The strengthened material allows for more efficient repairs and heavier swings.

- **Recipe** — Station: `fabricator` · 10s · *blueprint*
  - Skill: mechanical 20
  - Ingredients: depletedfuel x2, screwdriver

### Explosive Slug — `shotgunslugexplosive`
*Source: `Jobgear/Security/securityofficer_talent_items.xml`*

> A shotgun slug containing explosive material. Powerful, but still somewhat inaccurate on account of being fired out of a shotgun.

- **Recipe** — Station: `fabricator` · yields 6 · 10s · *blueprint*
  - Skill: weapons 40
  - Ingredients: plastic, incendium

### Slipsuit — `slipsuit`
*Source: `Jobgear/Security/securityofficer_talent_items.xml` · variant of `combatdivingsuit`*

> A modified Combat Diving Suit with additional diving fins that aid the user when moving in water. Sadly, the fins also make it difficult to walk on solid ground. Withstands pressure up to a depth of 5,700 meters.

- **Recipe** — Station: `fabricator` · 45s · *blueprint*
  - Skill: mechanical 20
  - Ingredients: combatdivingsuit, rubber x2, titaniumaluminiumalloy

### Depleted Fuel SMG Magazine — `smgmagazinedepletedfuel`
*Source: `Jobgear/Engineer/engineer_talent_items.xml` · variant of `smgmagazine`*

> A .45 caliber magazine for the SMG, containing rounds of depleted fuel ammo. Along with increased penetration, the ammo has been special-made to also inflict radiation sickness on the target.

- **Recipe 1** — Station: `fabricator` · 30s · *blueprint*
  - Skill: weapons 40, electrical 30
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), depletedfuel, any [munition_jacket] (Munition jacket material. Softer metals.), steel
- **Recipe 2 (recycle)** — Station: `fabricator` · 18s · *blueprint*
  - Skill: weapons 40, electrical 30
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), depletedfuel, any [munition_jacket] (Munition jacket material. Softer metals.), smgmagazinedepletedfuel (condition ≤10%)

### Fulgurium Stun Gun Dart — `stungundartfulgurium`
*Source: `Jobgear/Security/securityofficer_talent_items.xml`*

> A highly potent stun gun dart that will drop any would-be creep like a sack of potatoes.

- **Recipe** — Station: `fabricator` · yields 2 · 25s · *blueprint*
  - Skill: weapons 40
  - Ingredients: none

### Crimson Acid — `sulphuricacidsyringe`
*Source: `Jobgear/Medic/medic_talent_items.xml`*

> A mixture of strong acid and alien blood. Any living organism, provided they have blood circulation, absorbs the mixture into their bloodstream, causing heavy pain and limited mobility.

- **Recipe** — Station: `medicalfabricator` · yields 2 · 5s · *blueprint*
  - Skill: medical 30
  - Ingredients: sulphuricacid, alienblood, plastic

### Thermal Goggles — `thermalgoggles`
*Source: `Jobgear/Engineer/engineer_talent_items.xml`*

> A thermal imaging device that makes it easier to distinguish living targets in poor lighting conditions, even through solid obstacles.

- **Recipe** — Station: `fabricator` · 40s · *blueprint*
  - Skill: electrical 50
  - Ingredients: fpgacircuit, plastic, fulgurium

### Toy Hammer — `toyhammer`
*Source: `Jobgear/Clown/clown.xml`*

> Non-lethal but extremely annoying.

- **Recipe** — Station: `fabricator` · 20s
  - Ingredients: bikehorn, plastic

### Dementonite Wrench — `wrenchdementonite`
*Source: `Jobgear/Mechanic/mechanic_talent_items.xml` · variant of `wrench`*

> Fabricated from the poorly understood alien material dementonite. Holding it evokes a strange sense of unease.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 20
  - Ingredients: iron x2

### Hardened Wrench — `wrenchhardened`
*Source: `Jobgear/Engineer/engineer_talent_items.xml` · variant of `wrench`*

> A wrench that has gone through a process of hardening using depleted fuel. The strengthened material allows for more efficient repairs and heavier swings.

- **Recipe** — Station: `fabricator` · 10s · *blueprint*
  - Skill: mechanical 20
  - Ingredients: depletedfuel x2, wrench


## Labels

### Text Display — `textdisplay`
*Source: `Labels/labels.xml`*

> A scrolling text display.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: electrical 50
  - Ingredients: fpgacircuit, tin, silicon


## Materials

### Ballistic Fiber — `ballisticfiber`
*Source: `Materials/materials.xml`*

> Strong fiber strung from plastic and titanium. Used in the manufacture of armor.

- **Recipe** — Station: `fabricator` · 5s
  - Skill: mechanical 40
  - Ingredients: titanium, plastic x2

### Flash Powder — `flashpowder`
*Source: `Materials/materials.xml`*

> A quick burning powder, composed of magnesium and potassium. Used in flares and explosives.

- **Recipe** — Station: `fabricator,medicalfabricator` · 5s
  - Ingredients: magnesium, potassium x2

### Plastic — `plastic`
*Source: `Materials/materials.xml`*

> An easily shaped, synthetic material. Contains Silicon and Carbon. Used in circuitry and various equipment.

- **Recipe** — Station: `fabricator` · 5s
  - Skill: mechanical 20
  - Ingredients: silicon x2, carbon

### Steel Bar — `steel`
*Source: `Materials/materials.xml`*

> A strong metal alloy of iron and carbon. Used in fuel rod manufacturing, as well as many military applications.

- **Recipe** — Station: `fabricator` · 5s
  - Skill: mechanical 20
  - Ingredients: carbon, iron x2

### Titanium-Aluminum Alloy — `titaniumaluminiumalloy`
*Source: `Materials/materials.xml`*

> A very tough metal alloy. Used in durable diving gear and advanced weaponry.

- **Recipe** — Station: `fabricator` · 5s
  - Skill: mechanical 30
  - Ingredients: titanium, aluminium x2


## Medical

### Beer Bottle — `beerbottle1`
*Source: `Medical/buffs.xml`*

- **Recipe** — Station: `vendingmachine` · 1s · costs 60 mk
  - Ingredients: none

### Beer Bottle — `beerbottle2`
*Source: `Medical/buffs.xml` · variant of `beerbottle1`*

- **Recipe** — Station: `vendingmachine` · 1s · costs 60 mk
  - Ingredients: none


## Misc

### C-4 Block — `c4block_vipbombing`
*Source: `Misc/traitor_items.xml` · variant of `c4block`*

> A stable explosive compound.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 70
  - Ingredients: uex, plastic

### Coilgun Ammunition Box — `coilgunammobox_blanks`
*Source: `Misc/traitor_items.xml` · variant of `coilgunammobox`*

> Basic ammunition for the coilgun. Cheap, but lacks armor penetration.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: any [munition_core] (Core munition material. High-density metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 20
  - Ingredients: any [munition_core] (Core munition material. High-density metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Deepdiver Duck — `deepdiverduck`
*Source: `Misc/traitor_items.xml`*

> Subverting expectations.

- **Recipe** — Station: `fabricator` · 10s · traitors only
  - Skill: helm 10
  - Ingredients: rubber, lead

### Murder Weapon — `divingknife_murdermystery`
*Source: `Misc/traitor_items.xml` · variant of `divingknife`*

> Stabs, pokes, cuts and slashes.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: weapons 30
  - Ingredients: iron x2

### Calyx Extract — `huskeggs_huskroulette_harmless`
*Source: `Misc/traitor_items.xml` · variant of `huskeggs`*

> The Velonaceps calyx or "husk parasite" likes to bind itself to calcium, regardless of whether it's inside human bones or neatly packed inside a syringe.

- **Recipe** — Station: `medicalfabricator` · 30s
  - Skill: medical 30
  - Ingredients: huskeggsbasic, calcium

### Calyx Extract — `huskeggs_huskroulette_infect`
*Source: `Misc/traitor_items.xml` · variant of `huskeggs`*

> The Velonaceps calyx or "husk parasite" likes to bind itself to calcium, regardless of whether it's inside human bones or neatly packed inside a syringe.

- **Recipe** — Station: `medicalfabricator` · 30s
  - Skill: medical 30
  - Ingredients: huskeggsbasic, calcium

### Husk Figurine — `huskfigurine`
*Source: `Misc/traitor_items.xml`*

> A somewhat pleasant depiction of the Velonaceps calyx, made of aluminum.

- **Recipe** — Station: `fabricator` · 10s · traitors only
  - Ingredients: aluminium x2

### Pipe Tobacco — `pipetobacco`
*Source: `Misc/misc.xml`*

> Put it in your pipe and smoke it.

- **Recipe 1** — Station: `vendingmachine` · 1s · costs 190 mk
  - Ingredients: none
- **Recipe 2** — Station: `fabricator` · 20s
  - Skill: helm 30
  - Ingredients: none

### Murder Weapon — `screwdriver_murdermystery`
*Source: `Misc/traitor_items.xml` · variant of `screwdriver`*

> Makes electrical repairs and rewiring possible.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 20
  - Ingredients: iron x2

### Murder Weapon — `wrench_murdermystery`
*Source: `Misc/traitor_items.xml` · variant of `wrench`*

> Makes mechanical repairs possible.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 20
  - Ingredients: iron x2


## Pets

### Chitin Helmet — `chitinhelmet`
*Source: `Pets/PetItems.xml`*

> A tough helmet made of chitin.

- **Recipe** — Station: `fabricator` · 20s
  - Ingredients: chitin x3


## Tools

### Backpack — `backpack`
*Source: `Tools/tools.xml`*

> A bulky backpack that can hold a large amount of tools and supplies, at the cost of slightly impaired movement.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Ingredients: none

### Crowbar — `crowbar`
*Source: `Tools/tools.xml`*

> Forces doors and hatches open. Also a blunt weapon.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: mechanical 30
  - Ingredients: iron x2

### Fire Extinguisher — `extinguisher`
*Source: `Tools/tools.xml`*

> A handheld carbon dioxide extinguisher.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 20
  - Ingredients: aluminium, sodium x2

### Flamer — `flamer`
*Source: `Tools/tools.xml`*

> An incendiary weapon that fires a stream of burning welding fuel. Particularly effective with incendium fuel tanks.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: mechanical 30, weapons 20
  - Ingredients: steel x2, rubber x2

### Flare — `flare`
*Source: `Tools/tools.xml`*

> Temporary handheld light. Useful for marking a path while exploring outside the sub.

- **Recipe** — Station: `fabricator` · yields 12 · 10s
  - Ingredients: flashpowder x2, plastic

### Flashlight — `flashlight`
*Source: `Tools/tools.xml`*

> Handheld light.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 25
  - Ingredients: aluminium x2, any [lightcomponent]

### Fuel Rod — `fuelrod`
*Source: `Tools/tools.xml`*

> A bar of enriched uranium, for use within a reactor.

- **Recipe 1** — Station: `fabricator` · 15s
  - Skill: electrical 25
  - Ingredients: uranium, steel, lead
- **Recipe 2 (recycle)** — Station: `fabricator` · 10s
  - Skill: electrical 15
  - Ingredients: uranium, fuelrod (condition ≤10%)

### Fulgurium Fuel Rod — `fulguriumfuelrod`
*Source: `Tools/tools.xml`*

> A bar of enriched fulgurium, for use within a reactor. Generates significantly more heat and lasts longer than uranium fuel rods.

- **Recipe 1** — Station: `fabricator` · 15s
  - Skill: electrical 60
  - Ingredients: fulgurium, lead x2, steel
- **Recipe 2 (recycle)** — Station: `fabricator` · 10s
  - Skill: electrical 40
  - Ingredients: fulgurium, fulguriumfuelrod (condition ≤10%)

### Glowstick — `glowstick`
*Source: `Tools/tools.xml`*

> Temporary handheld light. Useful for marking a path while exploring outside the sub.

- **Recipe** — Station: `fabricator` · yields 4 · 10s
  - Ingredients: phosphorus x2, plastic

### Handheld Sonar — `handheldsonar`
*Source: `Tools/tools.xml`*

> Portable sonar, handy for exploration.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: mechanical 30
  - Ingredients: fpgacircuit, plastic

### Incendium Fuel Tank — `incendiumfueltank`
*Source: `Tools/tools.xml`*

- **Recipe 1** — Station: `fabricator` · 15s · *blueprint*
  - Skill: mechanical 40
  - Ingredients: aluminium x2, incendium
- **Recipe 2 (recycle)** — Station: `fabricator` · 10s
  - Skill: mechanical 30
  - Ingredients: incendiumfueltank (condition ≤10%), incendium

### Oxygenite Tank — `oxygenitetank`
*Source: `Tools/tools.xml`*

> A tank containing liquid Oxygenite.

- **Recipe 1** — Station: `fabricator` · 5s
  - Skill: mechanical 40
  - Ingredients: aluminium x2, liquidoxygenite x2
- **Recipe 2 (recycle)** — Station: `fabricator` · 5s
  - Skill: mechanical 40
  - Ingredients: oxygenitetank (condition ≤10%), liquidoxygenite x2

### Oxygen Tank — `oxygentank`
*Source: `Tools/tools.xml`*

> Portable oxygen container.

- **Recipe 1** — Station: `fabricator`
  - Skill: mechanical 20
  - Ingredients: aluminium x2
- **Recipe 2** — Station: `vendingmachine` · 1s · costs 120 mk
  - Ingredients: none

### Plasma Cutter — `plasmacutter`
*Source: `Tools/tools.xml`*

> Cuts through various materials using a jet of ionized oxygen.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: mechanical 30
  - Ingredients: steel x2, plastic x2

### Rifle Scope — `scope`
*Source: `Tools/tools.xml`*

> Can be attached to rifle-type weapons or held alongside single-handed weapons, allowing its user to see farther when aiming.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: weapons 40
  - Ingredients: iron, plastic, quartz

### Screwdriver — `screwdriver`
*Source: `Tools/tools.xml`*

> Makes electrical repairs and rewiring possible.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 20
  - Ingredients: iron x2

### Sonar Beacon — `sonarbeacon`
*Source: `Tools/tools.xml`*

> Produces a localized signal that can be detected by a sonar monitor, handheld sonar, or navigation terminal.

- **Recipe** — Station: `fabricator` · 15s
  - Skill: mechanical 30
  - Ingredients: fpgacircuit, plastic

### Sprayer — `sprayer`
*Source: `Tools/tools.xml`*

> Cleans or paints walls by spraying liquid on them.

- **Recipe** — Station: `fabricator` · 35s
  - Skill: mechanical 30
  - Ingredients: steel, plastic x2

### Syringe Gun — `syringegun`
*Source: `Tools/tools.xml`*

> Launches syrettes containing drugs or poisons.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: medical 50
  - Ingredients: aluminium x2, plastic x2

### Thorium Fuel Rod — `thoriumfuelrod`
*Source: `Tools/tools.xml`*

> A thorium bar, for use within a reactor. Generates slightly more heat and lasts longer than uranium fuel rods.

- **Recipe 1** — Station: `fabricator` · 15s
  - Skill: electrical 50
  - Ingredients: thorium, steel, lead x2
- **Recipe 2 (recycle)** — Station: `fabricator` · 10s
  - Skill: electrical 30
  - Ingredients: thorium, thoriumfuelrod (condition ≤10%)

### Toolbelt — `toolbelt`
*Source: `Tools/tools.xml`*

> A wearable container for storing tools and supplies.

- **Recipe** — Station: `fabricator` · 20s
  - Ingredients: none

### Storage Container — `toolbox`
*Source: `Tools/tools.xml`*

> A portable container for storing tools and supplies.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: mechanical 20
  - Ingredients: none

### Welding Fuel Tank — `weldingfueltank`
*Source: `Tools/tools.xml`*

> Fuel for the welding tool.

- **Recipe 1** — Station: `fabricator` · 10s
  - Skill: mechanical 20
  - Ingredients: aluminium x2, ethanol
- **Recipe 2 (recycle)** — Station: `fabricator` · 5s
  - Skill: mechanical 15
  - Ingredients: weldingfueltank (condition ≤10%), ethanol
- **Recipe 3** — Station: `vendingmachine` · 1s · costs 190 mk
  - Ingredients: none

### Welding Tool — `weldingtool`
*Source: `Tools/tools.xml`*

> One of the most crucial tools on board the submarine. Also works underwater.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: mechanical 30
  - Ingredients: steel x2, plastic x2

### Wrench — `wrench`
*Source: `Tools/tools.xml`*

> Makes mechanical repairs possible.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: mechanical 20
  - Ingredients: iron x2


## Weapons

### 40mm Grenade — `40mmgrenade`
*Source: `Weapons/weapons.xml`*

> Ammunition for grenade launcher.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: weapons 30
  - Ingredients: iron, uex

### 40mm Stun Grenade — `40mmstungrenade`
*Source: `Weapons/weapons.xml`*

> Ammunition for grenade launcher. Non-lethal.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: weapons 30
  - Ingredients: iron, phosphorus, flashpowder

### Physicorium Railgun Shell — `alienshell`
*Source: `Weapons/railgun.xml`*

> A super-heavy shell for the railgun, made from an alien material. Can be loaded with additional explosives that detonate upon impact.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 30
  - Ingredients: physicorium, titanium

### Physicorium Harpoon — `alienspear`
*Source: `Weapons/weapons.xml`*

> A harpoon for the harpoon gun, made of alien material.

- **Recipe** — Station: `fabricator` · yields 6 · 10s · *blueprint*
  - Skill: weapons 30
  - Ingredients: physicorium

### Boarding Pod — `boardingpod`
*Source: `Weapons/depthcharge.xml`*

> A single-use weapon used for launching troops inside enemy vessels. Put your least favorite assistant inside, load the pod into a depth charge loader, fire at the enemy and hope for the best!

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: steel x2, rubber, fpgacircuit

### C-4 Block — `c4block`
*Source: `Weapons/explosives.xml`*

> A stable explosive compound.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 70
  - Ingredients: uex, plastic

### Chaingun Ammunition Box — `chaingunammobox`
*Source: `Weapons/chaingun.xml`*

> A heavy box of ammo for the Chaingun.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 40
  - Ingredients: any [munition_core] (Core munition material. High-density metals.) x3, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 35
  - Ingredients: any [munition_core] (Core munition material. High-density metals.) x3, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Physicorium Chaingun Ammunition Box — `chaingunammoboxphysicorium`
*Source: `Weapons/chaingun.xml`*

> A backbreakingly heavy box of ammunition for the chaingun, utilizing Physicorium as its main material. These rounds have enough stopping power to occasionally stun any foe they hit.

- **Recipe 1** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 55
  - Ingredients: physicorium, any [advmunition_core] (Advanced core munition material. High-density metals.) x3, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s · *blueprint*
  - Skill: weapons 50
  - Ingredients: physicorium, any [advmunition_core] (Advanced core munition material. High-density metals.) x3, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Shredder Chaingun Ammunition Box — `chaingunammoboxshredder`
*Source: `Weapons/chaingun.xml`*

> A heavy box of ammunition for the chaingun. Designed to shred through flesh and armor of any enemy.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 60
  - Ingredients: any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.) x3, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 55
  - Ingredients: any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.) x3, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Coilgun Ammunition Box — `coilgunammobox`
*Source: `Weapons/coilgun.xml`*

> Basic ammunition for the coilgun. Cheap, but lacks armor penetration.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: any [munition_core] (Core munition material. High-density metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 20
  - Ingredients: any [munition_core] (Core munition material. High-density metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Explosive Coilgun Ammunition Box — `coilgunammoboxexplosive`
*Source: `Weapons/coilgun.xml`*

> Explosive ammunition for the coilgun. Explodes on impact, but contains less ammunition per box.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 50
  - Ingredients: c4block, any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 40
  - Ingredients: c4block, any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Piercing Coilgun Ammunition Box — `coilgunammoboxpiercing`
*Source: `Weapons/coilgun.xml`*

> Armor-piercing ammunition for the coilgun. Effective against armored targets, but a pricey option for unarmored targets.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 30
  - Ingredients: any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 25
  - Ingredients: any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Coilgun Harpoon Box — `coilgunharpoonbox`
*Source: `Weapons/coilgun.xml`*

> Harpoons that can be fired from a coilgun to reel in targets such as submarines and monsters.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: steel, organicfiber, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 25
  - Ingredients: steel, organicfiber, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Compound N — `compoundn`
*Source: `Weapons/explosives.xml`*

> A stable explosive compound.

- **Recipe** — Station: `medicalfabricator` · 20s
  - Skill: medical 60
  - Ingredients: aluminium, potassium, sulphuricacid

### Depth Charge Shell — `depthchargeshell`
*Source: `Weapons/depthcharge.xml`*

> A barrel of explosives. Will sink and then explode.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: iron x2, uex

### Depth Decoy Shell — `depthdecoyshell`
*Source: `Weapons/depthcharge.xml`*

> A decoy that can be deployed via the depth charge launcher. Will sink while producing a loud acoustic signal to attract attention away from the sub.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: iron x2, sonarbeacon

### Detonator — `detonator`
*Source: `Weapons/explosives.xml`*

> A device that detonates any contained explosive when receiving a signal.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 30, electrical 10
  - Ingredients: plastic, fpgacircuit

### Diving Knife — `divingknife`
*Source: `Weapons/weapons.xml`*

> Stabs, pokes, cuts and slashes.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: weapons 30
  - Ingredients: iron x2

### EMP Grenade — `empgrenade`
*Source: `Weapons/weapons.xml`*

> Damages electrical equipment.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: weapons 30, electrical 20
  - Ingredients: iron, copper, flashpowder

### Explosive Harpoon — `explosivespear`
*Source: `Weapons/weapons.xml`*

> A harpoon for the harpoon gun.

- **Recipe** — Station: `fabricator` · yields 2 · 10s
  - Skill: weapons 30
  - Ingredients: spear x2, uex

### Spreader Flak Shells Box — `flakcannonammobox`
*Source: `Weapons/flakcannon.xml`*

> A heavy box of wide-spread shrapnel ammo for the flak cannon. Good against swarms.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 20
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Explosive Flak Shells Box — `flakcannonammoboxexplosive`
*Source: `Weapons/flakcannon.xml`*

> A heavy box of ammo for the flak cannon, loaded with high explosive materials.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 50
  - Ingredients: c4block x2, any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 40
  - Ingredients: c4block x2, any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Gravity Flak Shells Box — `flakcannonammoboxgravity`
*Source: `Weapons/flakcannon.xml`*

> A heavy box of ammo for the flak cannon, loaded with alien dementonite-based gravity sphere technology.

- **Recipe 1** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 50
  - Ingredients: dementonite x2, any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s · *blueprint*
  - Skill: weapons 40
  - Ingredients: dementonite x2, any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Physicorium Flak Shells Box — `flakcannonammoboxphysicorium`
*Source: `Weapons/flakcannon.xml`*

> A backbreakingly heavy box of ammo for the flak cannon, utilizing Physicorium as its main material.

- **Recipe 1** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 40
  - Ingredients: physicorium, any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, any [munition_propulsion] (Munition propulsion materials.), aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s · *blueprint*
  - Skill: weapons 30
  - Ingredients: physicorium, any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, any [munition_propulsion] (Munition propulsion materials.), any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Focused Flak Shells Box — `flakcannondirectionalammobox`
*Source: `Weapons/flakcannon.xml`*

> A heavy box of low spread ammo for the flak cannon. Good against single targets.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 20
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [advmunition_tip] (Advanced bullet tip material. Hardened metals.), any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Frag Grenade — `fraggrenade`
*Source: `Weapons/weapons.xml`*

> General purpose fragmentation grenade. Use carefully.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 60
  - Ingredients: iron, uex

### Gravity Railgun Shell — `gravityshell`
*Source: `Weapons/railgun.xml`*

> For firing from a railgun. Alien dementonite-based gravity sphere technology pulls anything nearby towards the impact.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 30
  - Ingredients: dementonite, titanium

### Harpoon Coil-Rifle — `harpooncoilrifle`
*Source: `Weapons/weapons.xml`*

> An advanced harpoon gun, powered by an energy source to launch harpoons at high velocities.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 30
  - Ingredients: aluminium x2, plastic x2, copper x2

### Harpoon Gun — `harpoongun`
*Source: `Weapons/weapons.xml`*

> Launches harpoons, explosive harpoons, and alien harpoons.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 30
  - Ingredients: steel x2, plastic x2, tin x2

### HMG — `hmg`
*Source: `Weapons/weapons.xml`*

> Heavy Machine Gun, capable of dealing a lot of damage, provided the user is skilled enough to handle the recoil.

- **Recipe** — Station: `fabricator` · 75s · *blueprint*
  - Skill: weapons 65
  - Ingredients: physicorium x2, titaniumaluminiumalloy x3, rubber

### HMG Magazine — `hmgmagazine`
*Source: `Weapons/weapons.xml`*

> A magazine of 5.56mm rounds for the HMG

- **Recipe 1** — Station: `fabricator` · 35s · *blueprint*
  - Skill: weapons 40
  - Ingredients: magnesium, titaniumaluminiumalloy, any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.), steel
- **Recipe 2 (recycle)** — Station: `fabricator` · 35s · *blueprint*
  - Skill: weapons 40
  - Ingredients: magnesium, titaniumaluminiumalloy, any [advmunition_core] (Advanced core munition material. High-density metals.), any [advmunition_jacket] (Advanced munition jacket material. Softer metals.), hmgmagazine (condition ≤10%)

### IC-4 Block — `ic4block`
*Source: `Weapons/explosives.xml`*

> A compound made of C-4 and incendium.

- **Recipe** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 50
  - Ingredients: c4block, incendium

### Incendium Grenade — `incendiumgrenade`
*Source: `Weapons/weapons.xml`*

> Incendiary grenade. Use very carefully.

- **Recipe** — Station: `fabricator` · yields 2 · 20s · *blueprint*
  - Skill: weapons 40
  - Ingredients: iron x2, incendium

### Machine Pistol — `machinepistol`
*Source: `Weapons/weapons.xml`*

> A high rate of fire automatic weapon, using .45 (SMG) caliber magazines. Hard to aim.

- **Recipe** — Station: `fabricator` · 45s · *blueprint*
  - Skill: weapons 35
  - Ingredients: steel x2, plastic x2

### Nuclear Depth Charge — `nucleardepthcharge`
*Source: `Weapons/depthcharge.xml`*

> A barrel of really big explosives. Will sink and then explode.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: weapons 40
  - Ingredients: iron x2, uranium, ic4block

### Nuclear Depth Charge (cheap) — `nucleardepthchargecheap`
*Source: `Weapons/depthcharge.xml` · variant of `nucleardepthcharge`*

> A barrel of really big explosives. Will sink and then explode. Cheaply crafted by a talented engineer.

- **Recipe** — Station: `fabricator` · 30s · *blueprint*
  - Skill: electrical 40
  - Ingredients: iron x2, fuelrod (condition ≥80%), uex

### Nuclear Depth Decoy — `nucleardepthdecoy`
*Source: `Weapons/depthcharge.xml`*

> A decoy that can be deployed via the depth charge launcher. Will sink while producing a loud acoustic signal to attract attention away from the sub.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: weapons 40
  - Ingredients: nucleardepthcharge, sonarbeacon

### Nuclear Depth Decoy (cheap) — `nucleardepthdecoycheap`
*Source: `Weapons/depthcharge.xml` · variant of `nucleardepthdecoy`*

> A decoy that can be deployed via the depth charge launcher. Will sink while producing a loud acoustic signal to attract attention away from the sub. Cheaply crafted by a talented engineer.

- **Recipe** — Station: `fabricator` · 30s · *blueprint*
  - Skill: electrical 40
  - Ingredients: nucleardepthchargecheap, sonarbeacon

### Nuclear Railgun Shell — `nuclearshell`
*Source: `Weapons/railgun.xml`*

> A nuclear shell for the railgun. Causes a massive explosion.

- **Recipe** — Station: `fabricator` · 30s
  - Skill: weapons 40
  - Ingredients: steel, uranium, ic4block

### Nuclear Railgun Shell (cheap) — `nuclearshellcheap`
*Source: `Weapons/railgun.xml` · variant of `nuclearshell`*

> A nuclear shell for use with a railgun. Cheaply crafted by a talented engineer.

- **Recipe** — Station: `fabricator` · 30s · *blueprint*
  - Skill: electrical 40
  - Ingredients: steel, fuelrod (condition ≥80%), uex

### Physicorium Coilgun Ammunition Box — `physicoriumammobox`
*Source: `Weapons/coilgun.xml`*

> Coilgun ammunition made of alien material.

- **Recipe 1** — Station: `fabricator` · 20s · *blueprint*
  - Skill: weapons 40
  - Ingredients: physicorium, any [advmunition_core] (Advanced core munition material. High-density metals.) x2, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s · *blueprint*
  - Skill: weapons 30
  - Ingredients: physicorium, any [advmunition_core] (Advanced core munition material. High-density metals.) x2, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Pulse Laser Fuel Box — `pulselaserammobox`
*Source: `Weapons/pulselaser.xml`*

> A box of arranged chemicals and a focusing lens, useful for inducing intense bursts of energy. Used as ammo by the Pulse Laser.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 50
  - Ingredients: lithium, alienblood, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 45
  - Ingredients: lithium, alienblood, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Pulse Tri-Laser Fuel Box — `pulselaserammoboxtrilaser`
*Source: `Weapons/pulselaser.xml`*

> A box containing a special concoction of chemicals and rare materials. The lens used splits the laser in three, allowing it to hit multiple targets at once.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 65
  - Ingredients: fulgurium, alienblood, aluminium
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s
  - Skill: weapons 60
  - Ingredients: fulgurium, alienblood, any [ammobox] (Any empty ammunition box.) (condition ≤10%)

### Canister Railgun Shell — `railguncanistershell`
*Source: `Weapons/railgun.xml`*

> A refillable burst-type munition for the railgun. While the metal pellets it contains are emitted and scattered at high velocity, the shell itself is preserved upon firing, making it cheap to use.

- **Recipe 1** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: any [munition_core] (Core munition material. High-density metals.), steel x2
- **Recipe 2 (recycle)** — Station: `fabricator` · 8s
  - Skill: weapons 20
  - Ingredients: any [munition_core] (Core munition material. High-density metals.), railguncanistershell

### Railgun Harpoon — `railgunharpoon`
*Source: `Weapons/railgun.xml`*

> A massive harpoon that can be fired from a railgun to reel in targets such as submarines and large monsters.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: iron, ballisticfiber

### Railgun Shell — `railgunshell`
*Source: `Weapons/railgun.xml`*

> A basic, heavy shell for the railgun. Can be loaded with additional explosives that detonate upon impact.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 25
  - Ingredients: steel, iron

### Revolver — `revolver`
*Source: `Weapons/weapons.xml`*

> .38 caliber.

- **Recipe** — Station: `fabricator` · 35s · *blueprint*
  - Skill: weapons 35
  - Ingredients: steel x2, plastic

### Revolver Round — `revolverround`
*Source: `Weapons/weapons.xml`*

> .38 caliber. Might stop a person...

- **Recipe** — Station: `fabricator` · yields 12 · 20s · *blueprint*
  - Skill: weapons 30
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [munition_jacket] (Munition jacket material. Softer metals.)

### Rifle — `rifle`
*Source: `Weapons/weapons.xml`*

> A .30 caliber rifle with a manual reload mechanism. Slow rate of fire for unskilled users.

- **Recipe** — Station: `fabricator` · 60s · *blueprint*
  - Skill: weapons 55
  - Ingredients: steel x2, titaniumaluminiumalloy x2, plastic x2

### Rifle Round — `riflebullet`
*Source: `Weapons/weapons.xml`*

> A .30 caliber round for the rifle.

- **Recipe** — Station: `fabricator` · yields 6 · 20s · *blueprint*
  - Skill: weapons 30
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [munition_jacket] (Munition jacket material. Softer metals.), any [advmunition_tip] (Advanced bullet tip material. Hardened metals.)

### Riot Shotgun — `shotgun`
*Source: `Weapons/weapons.xml`*

> A shotgun designed for crowd control.

- **Recipe** — Station: `fabricator` · 60s · *blueprint*
  - Skill: weapons 55
  - Ingredients: steel x2, titaniumaluminiumalloy x2, plastic x2

### Shotgun Shell — `shotgunshell`
*Source: `Weapons/weapons.xml`*

> Ammunition for a shotgun. Lethal.

- **Recipe** — Station: `fabricator` · yields 6 · 20s · *blueprint*
  - Skill: weapons 30
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [munition_jacket] (Munition jacket material. Softer metals.), plastic

### Shotgun Rubber Shell — `shotgunshellblunt`
*Source: `Weapons/weapons.xml`*

> Ammunition for a shotgun. Less lethal.

- **Recipe** — Station: `fabricator` · yields 12 · 20s
  - Skill: weapons 30
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), rubber x2

### SMG — `smg`
*Source: `Weapons/weapons.xml`*

> A .45 caliber submachine gun.

- **Recipe** — Station: `fabricator` · 35s · *blueprint*
  - Skill: weapons 55
  - Ingredients: plastic, titaniumaluminiumalloy x2

### SMG Magazine — `smgmagazine`
*Source: `Weapons/weapons.xml`*

> A magazine for .45 caliber SMG rounds.

- **Recipe 1** — Station: `fabricator` · 25s · *blueprint*
  - Skill: weapons 40
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [munition_jacket] (Munition jacket material. Softer metals.), steel
- **Recipe 2 (recycle)** — Station: `fabricator` · 15s · *blueprint*
  - Skill: weapons 40
  - Ingredients: any [munition_propulsion] (Munition propulsion materials.), any [munition_core] (Core munition material. High-density metals.), any [munition_jacket] (Munition jacket material. Softer metals.), smgmagazine (condition ≤10%)

### Harpoon — `spear`
*Source: `Weapons/weapons.xml`*

> A harpoon for the harpoon gun.

- **Recipe** — Station: `fabricator` · yields 6 · 10s
  - Skill: weapons 20
  - Ingredients: steel

### Stun Baton — `stunbaton`
*Source: `Weapons/weapons.xml`*

> If verbal orders are insufficient, a high-voltage shock from a stun baton may be enough to beat an unruly crewmember into submission.

- **Recipe** — Station: `fabricator` · 10s
  - Skill: weapons 30
  - Ingredients: steel x2, plastic x2

### Stun Grenade — `stungrenade`
*Source: `Weapons/weapons.xml`*

> Produces bright light and a loud sound on detonation, which stuns nearby characters.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 30
  - Ingredients: iron, phosphorus, flashpowder

### Stun Gun — `stungun`
*Source: `Weapons/weapons.xml`*

> A device for firing electrified darts.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 40
  - Ingredients: steel x2, plastic x2

### Stun Gun Dart — `stungundart`
*Source: `Weapons/weapons.xml`*

> Causes electric shock to incapacitate a target. Non-lethal.

- **Recipe** — Station: `fabricator` · yields 2 · 20s
  - Skill: weapons 30
  - Ingredients: none

### Timed Detonator — `timeddetonator`
*Source: `Weapons/explosives.xml`*

> A version of the detonator with an adjustable timer, which detonates any contained explosive (by default) 8 seconds after being armed.

- **Recipe** — Station: `fabricator` · 5s
  - Skill: electrical 10
  - Ingredients: detonator, any [electricalwire]

### UEX — `uex`
*Source: `Weapons/explosives.xml`*

> A simple explosive compound made of sodium and phosphorus.

- **Recipe** — Station: `fabricator` · 20s
  - Skill: weapons 50
  - Ingredients: sodium, phosphorus

### Volatile Compound N — `volatilecompoundn`
*Source: `Weapons/explosives.xml`*

> An unstable explosive compound.

- **Recipe** — Station: `medicalfabricator` · 20s
  - Skill: medical 40
  - Ingredients: compoundn, flashpowder

