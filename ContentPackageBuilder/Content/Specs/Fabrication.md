# Fabrication Pipeline

How raw materials become the universal ingredients used in non-medical recipes. Specific recipes are defined elsewhere.

Everything here is possible with XML alone unless tagged:
- **[Lua]**: needs a Lua script
- **[C#]**: needs a C# mod

Items marked *new* don't exist in vanilla.

## Flow

1. Raw materials are mined or drawn from the sea and sky.
2. The arc furnace, electrolysis cell and fractionator turn them into refined materials.
3. The arc furnace and chemistry station turn refined materials into processed materials.
4. The CNC machine, 3D printer, lithography machine and assembly workbench turn processed materials into components.
5. Components and processed materials are the universal ingredients for every other recipe.
6. The deconstructor sends items back up the chain.

## Shared rules

- **Byproducts** [Lua]: some recipes also put a second item in the output slot.
- **Ignition**: the arc furnace is an ignition source for methane ignition (see Items/Weapons/Ranged.md) [Lua].

## Stations

### Arc furnace (`arcfurnace`) — new
- Smelts ores into metals and nonmetals
- Alloys steel and titanium-aluminium
- Melts glass
- Remelts scrap
- Very high power draw
- Byproducts: sulfur from sulfide ores, bismuth from galena, strontium from aragonite [Lua]

### Electrolysis cell (`electrolysiscell`) — new
- Splits water ice into oxygen and hydrogen
- Splits salt ores into magnesium, lithium and chlorine
- Reduces aluminium from its ores using cryolite
- Refines copper
- Every split gives two products, the second one as a byproduct [Lua]

### Fractionator (`fractionator`) — new
- Fills empty canisters with liquid methane from the sea
- Fills empty canisters with liquid nitrogen from the atmosphere

### Chemistry station (`chemistrystation`) — new
- Makes plastic and rubber from methane
- Makes ammonia, acid, propellant, high explosive and flash powder
- Makes aerogel and superconductor
- Purifies silicon, and chlorinates titanium ore before it is reduced in the arc furnace

### CNC machine (`cncmachine`) — new
- Machines metal into machined parts and pressure vessels
- Draws copper into wire
- Grinds glass into lenses

### 3D printer (`3dprinter`) — new
- Prints housings from plastic
- Prints seal kits from rubber
- Prints composite panels from ballistic fibre and plastic

### Lithography machine (`lithographymachine`) — new
- Makes FPGA circuits, and nothing else
- Rare: it can't be fabricated or bought, and is found only on some outposts and research stations
- This makes FPGA circuits a valuable resource to buy, trade and salvage

### Assembly workbench (`assemblybench`) — new
- Builds electric motors, battery cells, heating elements and electronics modules
- Final assembly for most finished items

### Deconstructor (`deconstructor`)
- Returns metals and processed materials from finished items, with some loss
- FPGA circuits, aerogel and superconductor only return scrap

## Raw materials

- **Ores**: the vanilla ores from minerals.xml
- **Water ice** (`waterice`) — new: Titan's bedrock, mined like ore. Used for oxygen, hydrogen and acid
- **Liquid methane** (`liquidmethane`) — new: drawn from the sea. Used for fuel, plastic, rubber, hydrogen, carbon and high explosive
- **Liquid nitrogen** (`liquidnitrogen`) — new: drawn from the atmosphere. Used for ammonia, pneumatic charges and as an inert gas
- **Scrap** (`scrap`): remelted into steel. Also used as improvised gauss ammo

## Refined materials

### Metals
- **Iron** (`iron`): used for steel, motors and battery cells
- **Copper** (`copper`): used for wire, superconductor and FPGA circuits
- **Aluminium** (`aluminium`): electrolysed from its ores. Used for titanium-aluminium, battery cells and propellant
- **Titanium** (`titanium`): ilmenite and titanite are chlorinated, then reduced with magnesium. Used for titanium-aluminium, pressure vessels and armour
- **Lead** (`lead`): used for solder in circuits, radiation shielding and bullet cores
- **Magnesium** (`magnesium`): electrolysed from langbeinite. Used for titanium refining and flash powder
- **Lithium** (`lithium`): electrolysed from triphylite and amblygonite. Used for battery cells and glass that survives the cold
- **Uranium** (`uranium`): used for fuel rods and, once depleted, penetrators
- **Bismuth** (`bismuth`) — new: a byproduct of lead smelting. Used for superconductor and fuses

### Nonmetals
- **Carbon** (`carbon`): from graphite, diamond, or splitting methane. Used for steel, reducing ores, electrodes and heating elements
- **Silicon** (`silicon`): reduced from quartz with carbon. Used for FPGA circuits and aerogel
- **Phosphorus** (`phosphorus`): used as an FPGA dopant, and in battery cells, incendiaries and fertiliser
- **Sulfur** (`sulfur`) — new: a byproduct of smelting sulfide ores. Used for acid and rubber
- **Chlorine** (`chlorine`): a byproduct of salt electrolysis. Used for titanium refining, silicon purification, propellant and flash powder
- **Calcium** (`calcium`): treated as lime. Used as steelmaking flux and in superconductor
- **Strontium** (`strontium`) — new: a byproduct of aragonite. Used for superconductor and red flares

### Gases
- **Oxygen** (`oxygentank`): split from water ice. Used for breathing, oxidiser weapons, steelmaking, acid and torches
- **Hydrogen** (`hydrogentank`) — new: split from water ice or methane. Used for ammonia, silicon purification and torch fuel

## Processed materials

### Arc furnace
- **Steel** (`steel`): used for machined parts, structure, motors, pressure vessels and barrels
- **Titanium-aluminium alloy** (`titaniumaluminiumalloy`): used for armour, suit frames and light weapon frames
- **Glass** (`glass`) — new: fused quartz with lithium. Used for lenses, lamps and visors

### Chemistry station
- **Plastic** (`plastic`): polyethylene made from methane. Used for housings, ballistic fibre, composite panels and wire insulation
- **Rubber** (`rubber`): synthetic rubber cured with sulfur. Used for seals, insulation and propellant binder
- **Ballistic fibre** (`ballisticfiber`): drawn from plastic. Used for armour, tethers and composite panels
- **Ammonia** (`ammonia`) — new: nitrogen and hydrogen. Used for high explosive, propellant, flash powder and fertiliser
- **Acid** (`sulphuricacid`): sulfuric acid from sulfur, oxygen and water. Used for FPGA etching, uranium processing and high explosive
- **Propellant** (`propellant`) — new: ammonium perchlorate, aluminium and rubber. Used for cartridges, shell charges and rockets
- **High explosive** (`uex`): used for charges, shells and mining
- **Flash powder** (`flashpowder`): magnesium and perchlorate. Used for flares, flashbangs and primers
- **Aerogel** (`aerogel`) — new: silica foam. Used for suits, cryogenic tanks, hull insulation and heater jackets
- **Superconductor** (`superconductor`) — new: BSCCO tape from bismuth, strontium, calcium and copper. Used for gauss coils, rails, magnets and power cables

## Components

### CNC machine
- **Machined parts** (`machinedparts`) — new: gears, springs and bearings. Used for weapons, motors, pumps, doors and tools
- **Pressure vessel** (`pressurevessel`) — new: used for gas tanks, pneumatic charges, torpedoes and suits
- **Copper wire** (`copperwire`) — new: used for motors, electronics, power cabling and heating elements
- **Lens** (`lens`) — new: used for scopes, periscopes and lamps

### 3D printer
- **Housing** (`housing`) — new: used for electronics, tools and ammo boxes
- **Seal kit** (`sealkit`) — new: used for suits, pumps, hatches and tanks
- **Composite panel** (`compositepanel`) — new: used for armour, hull plating and light frames

### Lithography machine
- **FPGA circuit** (`fpgacircuit`): used for all programmable electronics and electronics modules

### Assembly workbench
- **Electronics module** (`electronicsmodule`) — new: FPGA circuit, copper wire and housing. Used for sonar, detectors, scopes, guided torpedoes, gauss weapons, engines and chargers
- **Electric motor** (`electricmotor`) — new: used for pumps, engines, fans and drills
- **Battery cell** (`batterycell`): lithium iron phosphate. Used for tools, weapons and suits
- **Heating element** (`heatingelement`) — new: graphite in a steel sheath. Used for breech heaters, suit heaters, stations and cookers
