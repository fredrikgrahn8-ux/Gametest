# Structures and crafting on paper

Paper test of sections 10.3 and 7.7 in [the game concept](../game-concept.md). The model is
[structure_model.py](structure_model.py), the output [output-structure.txt](output-structure.txt). It reads its
base numbers from [the economy model](economy-and-scale.md). All numbers are assumptions; the test looks for
faults in the form of the rules, not for balance values.

## The answers

| Question | Answer |
|---|---|
| Are ten plot rights enough for a village of five households? | Yes, with a margin |
| Does a power grid cost a fraction of cassettes? | Yes, about a hundredth. That is too little. |
| Does the cassettes' limit on ore remain on a power grid? | Only as long as no employee empties the silo |
| Does tool wear keep mass production in check? | No. It is a surcharge of a few percent. |
| Does a template die when the vein runs dry? | Not with these numbers |

## Finding 1. Ten plot rights are enough

| Household | Structures | Plot rights | Power per day |
|---|---|---|---|
| Prospector | Dwelling, three harvesters, depot | 5 | 65 |
| Farmer | Dwelling, six crop fields, waterworks | 8 | 40 |
| Craftsperson | Dwelling, workshop, two factories, shop | 10 | 495 |
| Trader | Dwelling, two shops, two warehouses, cantina | 6 | 17 |
| Fighters | Dwelling, depot | 2 | 5 |
| Alone with the whole chain | Dwelling, three harvesters, crop field, workshop, factory | 10 | 317 |

- A village with one household of each kind uses 37 of 50 plot rights, with the power plant, clinic and terminal
  counted. A town with five of each uses 188 of 250.
- The craftsperson is the only one who hits the ceiling. Two factory lines and a shop is what one person can have.
- A lone player can have the whole chain once. It works, but on a small scale.
- **The concept does not say who carries the plot rights for what is shared** (power plant, clinic, terminal,
  wall). Here they are counted against the residents', and it fits.

## Finding 2. A household is an account

Five households are five accounts. A person with five accounts has fifty plot rights and is a village alone, with
a power grid, terminal and clinic. The threshold of five households then does not measure that five people chose
to live together.

## Finding 3. The power grid is almost free, and then all manufacturing moves to the village

The village's power plant runs on low-grade fuel from its own harvesters. A fuel harvester yields 40 cells net per
day and costs 0.03 parts in wear, that is, under a hundredth of a cell per cell. A cassette costs one cell per
cell.

| | On cassettes | On the village's power grid |
|---|---|---|
| Power for the village, factories running a third of the time | 2,300 cells a week | Eight fuel harvesters |
| Cost to make a part (power, ore, tools) | 15.4 cells | 5.3 cells |

- A factory on a power grid makes the same goods for a third of the cost. The workshop on free land and the
  factory in the megacity's industrial district cannot compete if they pay full price for power.
- The cell is also the currency. A village with fuel harvesters makes its own money at almost no cost. The economy
  model already counts on player power (unsealed cells), but there it was limited by the number of sites for
  low-grade fuel, not by a village's need.
- **The factories are the village's big load.** Two lines running around the clock draw 480 of the village's 647
  cells a day. Then sixteen fuel harvesters are needed, and the village's five households have room for twelve
  beyond the ore harvesters. The harvester ceiling thus becomes the limit on how much a village can manufacture.
  It is a limit nobody has chosen.

## Finding 4. An employee who empties the silo removes the cassettes' limit

The cassettes were set so that extraction would follow how often the harvester is visited (economy and scale,
finding 11).

| The owner visits every | Uptime on cassettes | On a power grid, silo as the limit | On a power grid with an employed NPC |
|---|---|---|---|
| 1.5 days | 100% | 100% | 100% |
| 3 days | 50% | 50% | 100% |
| 7 days | 21% | 21% | 100% |
| 14 days | 11% | 11% | 100% |

- On a power grid the silo takes over the cassette's role, and the limit remains if the silo holds as many days
  as the cassettes last.
- Section 10.3 lets NPC residents be employed to empty the outbound store and run the round. Then the harvester
  runs evenly. With all player harvesters in even operation, ore capacity becomes 16 times the need at 500
  concurrent players and 33 times at 5,000.
- The same holds for the factory: with an employee who refills and empties it, only power and materials are the
  limit.

## Finding 5. Tool wear is a surcharge, not a brake

A line makes 24 parts a day and draws the ore of six harvesters.

| Concurrent | Need, parts per day | Lines needed | Lines that can exist (5% craftspeople, two each) | Overcapacity |
|---|---|---|---|---|
| 50 | 115 | 5 | 30 | 6 times |
| 500 | 199 | 8 | 300 | 36 times |
| 5,000 | 1,364 | 57 | 3,000 | 53 times |

- If a tool set costs three parts and lasts a hundred uses, the surcharge is 3%. At twenty uses it is 15%.
  Neither holds a line back.
- What limits is demand. There can be tens of times more lines than the world needs, so most stand idle and the
  price of everyday goods falls toward cost. It resembles the model it follows, where makers compete on quality
  and location, and it fits cheap everyday goods.
- The need in the model is only replacement of wear. New builds, ammunition and furnishings are not counted, so
  the overcapacity is overestimated, but hardly by a factor of thirty.

## Finding 6. With these numbers no template dies

A vein of 2,000 tons where 30% holds a narrow band is enough for 30,000 items if each takes 20 kg of fine
material. "No template is forever" holds only if the fine material is truly rare: small pockets of tens of tons,
or a property that varies within the vein so that only a small part holds the band.

## What needs deciding

1. What a household is, so that five accounts held by one person are not a village.
2. What power from a power grid should cost against cassettes. A hundredth makes the village the only place to
   manufacture.
3. Whether fuel harvesters count against the harvester ceiling, or whether the power plant has a source of its own.
4. Whether employed NPCs may empty harvesters and fill factories, and what that costs in that case.
5. Whether tool wear should be a brake or just a market.
6. How rare the fine material is.

## Decisions

| Question | Decision |
|---|---|
| Household | A dwelling counts as a household as long as its owner has been in it during the last month |
| Power grid price | The power plant draws fuel and parts. Grid power should cost about a third of cassettes. |
| Power plant source | The planet's own: geothermal, wind, tide, solar or fuel. The harvester ceiling is not touched. |
| Employees | Refill and empty factory, shop and farm. The harvester's silo is emptied only by players or haulers on contract. |
| Tool wear | A market, not a brake. Demand limits. |
| Fine material | The vein varies inside. A pocket of a few tens of tons holds the peak values. |
| The shared | Stands on the site's own plot rights, more the more households |

The decisions are entered in the concept (sections 10.3 and 7.7) and not tested a second time.

## Assumptions

- Power per structure, plot rights per structure and the households' sets are set for the test.
- A line makes 24 parts a day. A part is the economy model's unit: 5 tons of ore and 10 cells.
- Ore costs one cell per ton in the cost comparison.
- Five percent of the accounts are craftspeople with two lines each.

## Limitations

The farm, orders, contract manufacturing, dismantling and warranty are not tested. The model does not count
prices, only capacity and cost. The incomes of the player towns are tested separately ([towns](../paper-tests/towns.md)).
