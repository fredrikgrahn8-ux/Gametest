# Money as Fuel: the Money Supply on Paper

A paper test of item 17 in [the game concept](../game-concept.md), section 15: *Money as fuel holds the price
level.* The question is: does the money run out when the world works hard, and do players save cells instead of
using their gear?

- The model: [`money_model.py`](money_model.py). Run with
  `python3 docs/model/money_model.py > docs/model/output-money.txt`.
- The output the text builds on: [`output-money.txt`](output-money.txt).
- The energy demand and the capacities are read from [the economy model](economy-and-scale.md)
  (`economy_model.py` and `economy_model2.py`).

**This is a model on assumed numbers, not a measurement.** There is no game to measure. The model cannot say what
a cell should be worth. It can show where the form of the rules holds and where it fails, and for each finding I
say whether it still stands when an assumption is halved or doubled.

## The answer in brief

**Verdict: Partly.**

| Question | Answer |
|---|---|
| Does the price level hold through an ordinary year? | **Yes**, at 50 and at 5,000. Prices move between 0.94 and 1.11 over the seasons. |
| Does the money run out when the world works hard? | **Yes, for a time.** A siege that burns double or a blockade that stops Meridian for two weeks lowers prices by 29–37% in two weeks. They come back within the year after. |
| Does charging respond when the cell becomes worth more (the anchor)? | **Not by itself.** Charging a sealed cell costs 2% of its value in energy. How much is charged is Meridian's decision, and the concept gives Meridian no rule. At 5,000 the capacity is not enough even with a good rule. |
| Do players park their gear because the fuel is money? | **Only a few days, and only during a crisis.** It pays when prices fall more than 23% in a week. That happens for up to five days during a siege, a blockade or a double harvest, never in an ordinary year. |
| Do players hoard cells? | If they do, it is **harmless at 50 and a problem at 5,000**: a third of income saved lowers prices to 0.79 in a year, and they stay there as long as the saving continues. |
| Are the account credits covered? | The concept does not say it outright. With full cover or half, nothing happens. With a fifth, the vault runs out during a blockade. |
| What does the ship do to the money supply? | **Almost nothing.** It moves at most 9% of a day's consumption at 50 and 0.3% at 5,000. |

The three numbers that carry the verdict:

1. **The money supply lasts 27 days of consumption.** A blockade of 14 days takes half, if nothing else charges.
2. **At 5,000 the world can charge 1.22 times what it consumes on average.** A siege demands 2 times.
3. **A sealed cell costs 2% of its value to charge.** No cost holds back. The charging is politics.

## What the model does

The model steps day by day through three year cycles of 56 days: one year to get in step, the year that is tested
and one year after to see whether prices come back. It follows:

- **charging:** sealed cells at Meridian and unsealed ones in player power plants;
- **fuel:** cells burned up by vehicles, harvesters, factories and weapons. Unsealed ones are burned first,
  because they cannot be deposited;
- **accounts:** account credits and the cells in Meridian's vault behind them;
- **the ship:** the net flow of cells on shuttle day, once a week;
- **hoarding:** cells put aside and not used;
- **goods:** what is made, and a **price level** P from the money supply against the goods.

P = 1.00 at the start. P below 1 is deflation: a cell buys more. The cell's value in goods is 1/P.

Three things drive the dynamics:

- When the cell becomes worth more, the world burns somewhat less (energy has become dearer).
- When the cell becomes worth more, more is charged, up to the capacity (the concept's anchor).
- If prices fall faster than the profit on one cycle, it pays to park, and half the gear stands still those days.

The cases tested, all in year two:

| Case | What happens |
|---|---|
| a) Base case | Only the seasons: winter 0.85, spring 1.05, summer 1.00, autumn 1.10 in activity |
| b) Double harvest | Autumn double activity: double the fuel and double the goods |
| c) Siege | Autumn double the fuel, no more goods |
| d) Blockade | Meridian's reactors charge nothing on days 14–27 (spring) |
| e) Hoarding | Players put a third of their income in a pile as cells, and do not use it during the year |
| f) The ship takes out money | The world buys more from the ship than it sells: 20% of trade leaves each week |

## Assumptions

All are stated with a comment at the top of `money_model.py`.

| Assumption | Value | Where from |
|---|---|---|
| Consumption per day, the starting position | 22,600 cells at 50, 733,000 at 5,000 | The economy model's energy demand, minus the megacity's base load (power direct, no cells), minus 10% via villages' power grids (my assumption) |
| Meridian's charging capacity | 150,000 at 50; 815,000 at 5,000 | 150 sites for high-purity isotopes (the economy model). At 5,000: built out with a new step at 85% utilization (`economy_model2.py`) |
| Player power plants' capacity | 2,000 at 50; 80,500 at 5,000 | 982 sites for low-grade fuel at 40 cells each (the economy model), more with the hub towns. Built out in step with the players up to 1,000 (my assumption). Goes to half at normal value (mine) |
| Money held | 21 days of turnover, that is 27 days of consumption | My assumption |
| Turnover | 1.3 times the energy burned | The economy model, part G |
| Share of money on account | Half | My assumption (8.2: the town pays by account) |
| The vault's cover | One cell per credit | The concept does not say it explicitly, see finding 6 |
| Burning responds to value | 0.3 | My assumption (real energy in the short term: 0.1–0.3) |
| Charging responds to value | 2 | My assumption |
| Cycle and profit | 7 days from fuel to sold goods, 30% markup | The markup from the economy model, the cycle my assumption |
| Seasons | 14 days each, activity 0.85 / 1.05 / 1.00 / 1.10 | The length from 4.4, the swings mine |
| The ship | 30,000 cells of trade each way a week; the net at most half, full at 20% price difference | 5,000 tons of bulk (the economy model) at 3 cells, times two for other goods. The rest my assumption |
| Players' share of income | 12% at 50, 65% at 5,000 | Players' share of the energy in the economy model |

## Finding 1. An ordinary year holds

Season by season, the base case. P at the end of the season.

| Season | Activity | P at 50 | P at 5,000 |
|---|---|---|---|
| Winter | 0.85 | 1.11 | 1.11 |
| Spring | 1.05 | 0.97 | 0.97 |
| Summer | 1.00 | 0.99 | 0.99 |
| Autumn | 1.10 | 0.94 | 0.94 |

Over the year, in cells:

| | 50 | 5,000 |
|---|---|---|
| Charged, sealed | 1,213,000 | 38,856,000 |
| Charged, unsealed | 55,000 | 2,258,000 |
| Burned | 1,265,000 | 41,048,000 |
| The ship, net | −1,300 | −1,600 |
| Money supply, start and end | 616,000 → 617,000 | 19.78 → 19.84 million |

- Everything that is charged is burned up within the year. The money supply stands still.
- Winter gives a little inflation and autumn a little deflation, about 10%. It is a pulse, not a drift.
- The pattern is the same at 50 and 5,000 because no capacity runs out in an ordinary year.

## Finding 2. When the world burns double, the money runs out for a time

The year with the strain. P min and P after a year; loss = the share of goods that did not get made; weekly drop =
largest price fall in a week; park = days when drifting gives a loss.

| Case | N | P min | P after | Loss | Weekly drop | Park |
|---|---|---|---|---|---|---|
| b) Double harvest | 50 | 0.68 | 0.96 | 7% | 29% | 4 |
| c) Siege | 50 | 0.71 | 0.94 | 1% | 20% | 0 |
| d) Blockade | 50 | 0.70 | 0.94 | 3% | 24% | 2 |
| b) Double harvest | 5,000 | 0.58 | 0.95 | 9% | 32% | 5 |
| c) Siege | 5,000 | 0.63 | 0.93 | 2% | 24% | 1 |
| d) Blockade | 5,000 | 0.70 | 0.94 | 6% | 24% | 3 |

- **The siege is the cleanest test.** It burns double and makes no more goods. At 5,000 the money supply shrinks
  from 19.8 to 11.5 million cells during the autumn, and prices fall by 37%.
- **The blockade takes half the money at 50.** Meridian charges 21,600 cells a day, and fourteen days without it
  is 300,000 of 617,000. The player power plants charge 2,000 a day and do not fill the gap.
- **The double harvest is mostly the goods' doing.** With money that is not fuel (the comparison in finding 3),
  prices fall almost as much, to 0.65–0.67. Twice as many goods for the same money gives lower prices in any
  currency. The fuel makes the fall 7 points deeper at 5,000.
- **Prices come back.** A year after, they stand at 0.93–0.96 in all three cases, the same as in the base case.
  There is no spiral downward, only a dip.

## Finding 3. The anchor is a rule that is missing, not a cost

The concept says that every kilowatt hour has cost work, and that too much money becomes energy. The idea is that
money that becomes dear makes it profitable to charge more. But by the economy model's numbers, charging costs
almost nothing:

- A harvester on high-purity isotopes yields 1,000 cells a day and draws 20. **The energy in a sealed cell costs 2%
  of its value**, plus work and wear.
- A harvester on low-grade fuel yields 60 and draws 20. **An unsealed cell costs 33%.**

Counted in energy, Meridian thus earns about 98% on each cell. No price of isotopes or labor holds back. How much
is charged is Meridian's decision, and the concept does not say what Meridian decides.

I tested five ways for Meridian to charge, and a comparison where money is not fuel. P min / P after a year:

| Case | N | Follows value (the text today) | Without unsealed | Monopoly: charges the same amount | Charges to hold P = 1 | As the last, with a stock | Money that is not fuel |
|---|---|---|---|---|---|---|---|
| Siege | 50 | 0.71 / 0.94 | 0.71 / 0.94 | 0.64 / 0.86 | **0.96 / 0.98** | 0.96 / 0.98 | 0.95 / 0.95 |
| Blockade | 50 | 0.70 / 0.94 | 0.70 / 0.94 | 0.68 / 0.89 | 0.65 / 0.98 | **0.88 / 0.98** | 0.95 / 0.95 |
| Siege | 5,000 | 0.63 / 0.93 | 0.62 / 0.93 | 0.63 / 0.78 | 0.64 / 0.95 | **0.87 / 0.98** | 0.95 / 0.95 |
| Blockade | 5,000 | 0.70 / 0.94 | 0.67 / 0.94 | 0.67 / 0.83 | 0.62 / 0.97 | **0.86 / 0.98** | 0.95 / 0.95 |
| Hoarding | 5,000 | 0.79 / 0.78 | 0.78 / 0.77 | 0.67 / 0.62 | 0.80 / 0.78 | **0.98 / 0.85** | 0.59 / 0.38 |

- **At 50 the capacity exists.** Meridian can charge 6.7 times what the world burns. A rule that charges to hold
  prices handles the siege completely (0.96). The answer "charging follows value" is too sluggish: the cell must
  become 40% more valuable before charging has doubled.
- **At 5,000 it does not exist.** Meridian is built out for the average demand with an 18% margin. No rule for how
  much is charged helps when the reactors are already running flat out. What helps is a **stock of charged
  cells**, ten days of consumption, filled with spare capacity in calm seasons and released when cells become dear.
- **A monopoly that holds back** makes the dip somewhat deeper and, more important, makes prices not come back:
  0.78–0.89 a year after instead of 0.93–0.94.
- **A blockade is a money problem only for money that is fuel.** With money that is not fuel, a blockade stops the
  energy but not the money, and prices do not move. It is the fuel that makes the blockade a money crisis.
- The stock at 5,000 is 7.3 million cells. The spare capacity fills it in about 60 days, a year. After a crisis it
  is not full again until the next year.

## Finding 4. Parking pays only in a crisis, and then only a few days

A player who burns a cassette gets back 1.3 times its value a cycle later. If prices have fallen by more than 23%
(0.3/1.3) in the meantime, they would have earned more by letting the cell lie. Then it pays to park.

| Case | Largest weekly drop at 50 | at 5,000 | Days when parking pays |
|---|---|---|---|
| Base case | 8% | 8% | 0 |
| Double harvest | 29% | 32% | 4 and 5 |
| Siege | 20% | 24% | 0 and 1 |
| Blockade | 24% | 24% | 2 and 3 |
| Hoarding | 9% | 10% | 0 |

- **In an ordinary year no one parks.** The profit on one cycle is three times the largest weekly drop.
- **In a crisis the drop is near the threshold.** For a few days it pays to wait, just when the world needs the
  most work.
- **The threshold is the profit per cycle.** With 15% profit instead of 30%, it sits at 13% a week, and then
  people park also under the proposal with a stock. The harder competition squeezes profits, the more sensitive
  the world becomes.
- Parking stops itself: what stands still burns nothing, and the money stops disappearing. There is no spiral in
  the model.

## Finding 5. Hoarding is harmless at 50 and a problem at 5,000

A third of players' income is put aside as cells all year.

| | 50 | 5,000 |
|---|---|---|
| Hoarded during the year | 65,000 cells (10% of the money) | 10.2 million (51%) |
| P min during the year | 0.93 | 0.79 |
| P a year after | 0.93 | 0.78 |

- **At 50 players are 12% of the economy.** The NPC actors carry the rest, and their money moves.
- **At 5,000 players are 65%.** What they save must be charged anew, and Meridian is already near the ceiling.
  Prices fall slowly (at most 10% a week) and do not come back as long as the saving continues.
- The hoarding gives no parking. It gives a slow deflation that rewards the one who saves, and that is an
  invitation to save more.
- The economy model's part G counted on running fees on wealth to keep the piles still. Such a fee reaches
  accounts, but not cells in the pocket, which are untraceable (8.2). Whoever hoards cells escapes it.

## Finding 6. The account credits: the concept does not say whether they are covered

What the concept says:

- A sealed cell "can be deposited into an account" (8.2). An unsealed one cannot.
- Account credits are held at Meridian's bank and are "safe, traceable, can be frozen" (8.2).
- "Switching between them costs and leaves a trace" (8.2). That hints that a credit can be withdrawn as cells, but
  it does not say so.
- "Every credit and every gram has a named source and a sink" (3.5). The ledger is the only one that may create or
  destroy anything (16.2).
- Players can lend capital against interest (7). That moves money that already exists.

What it does not say: whether the deposited cell stays in a vault, whether Meridian may burn it or lend it out, and
whether Meridian can issue credits without cells. I read the rule on sources as saying that a credit may not arise
without a cell. But nothing prevents the cell from being burned afterward, and then the credit is a promise, not a
cell.

The blockade with different cover:

| Cells in the vault per credit | The vault's lowest at 50 | at 5,000 | Days when withdrawals are denied, 50 / 5,000 |
|---|---|---|---|
| 1.0 (full cover) | 187,000 | 6.1 million | 0 / 0 |
| 0.5 | 26,000 | 857,000 | 0 / 0 |
| 0.2 | 0 | 0 | 15 / 35 |

- **With full cover or half, the vault holds** through a blockade of two weeks.
- **With a fifth, the vault runs out.** Whoever wants to withdraw cells to run their machines cannot, for two to
  five weeks. That is a bank run. It can be a story, but it breaks "every credit has a source".
- The cover does not change the price level in the model. It decides only whether the town and the wilderness hold
  together when cells are scarce.

## Finding 7. The ship is too small to move the money supply

| | 50 | 5,000 |
|---|---|---|
| The ship's largest net flow, cells per day | 2,100 | 2,100 |
| As a share of consumption | 9% | 0.3% |
| Net during the year, the blockade | +38,000 | +67,000 |
| Net during the year, the world buys more than it sells | −44,000 (7% of the money) | −49,000 (0.25%) |

- **At 50 the ship is a weak shock absorber.** When cells are dear here, the world sells more to the ship and gets
  cells back. It takes the edge off a crisis but does not save it.
- **At 5,000 it is not visible.** The ship's cargo hold is fixed, the economy is 32 times larger.
- The concept does not say what the ship pays with, cells or credits, and not whether trade must balance. If the
  world buys more than it sells, money goes out with the ship, but so slowly that it does not matter.
- Section 8.4 calls the ship "the valve" against a poor megacity. For goods that may be so. For money it is no
  valve.

## Finding 8. Unsealed charging changes almost nothing

With and without the player power plants (finding 3, column two) the difference is at most 3 points in P min. The
power plants can charge 2,000 cells a day at 50 and 80,500 at 5,000, which is 9–11% of consumption. They are too
few to carry a crisis. The economy model reached the same conclusion from another direction: the sites for
low-grade fuel suffice for at most a fifth of the demand.

The concept says the player power plants keep the world running during an energy shortage (4.5). With these
numbers they do not. To carry a blockade at 5,000 on their own, they would need to charge about nine times as much.

## What the verdict depends on

Each assumption halved and doubled (table G in the output). P min and verdicts:

- **The verdicts for siege, blockade and double harvest are No under every variation**, with two exceptions:
  - If everyone holds twice as much money (42 days of turnover), the blockade becomes Partly at both sizes (0.80
    and 0.81), and the siege at 5,000 likewise (0.75).
  - With twice the profit per cycle, the blockade at 50 becomes Partly, because parking pays less.
- **P min for the siege at 5,000 lies between 0.56 and 0.75** across all variations.
- **The hoarding at 5,000 is No under all variations** (0.71–0.85).
- **The proposal with a stock and a price rule holds the blockade at 5,000** (0.86) under most variations. It
  becomes Partly if the money held is halved (0.77), if Meridian's margin is halved (0.82), if prices move twice as
  fast or if the seasons swing twice as much. It becomes No if the profit per cycle is halved, because parking then
  pays.

Two assumptions thus carry the verdict: **how much money there is against consumption**, and **the profit per
cycle**, which sets the threshold for parking. The rest moves the numbers but not the verdict. That charging has no
cost that holds back, and that the capacity at 5,000 is 1.22 times the average, follow from the economy model's
numbers and stand under all variations.

## Verdict

**Partly.** Money as fuel holds the price level through an ordinary year, at 50 and at 5,000 players. The ship and
unsealed charging play almost no part in that.

**It fails when the world burns more than it can charge.** A siege, a blockade of Meridian's reactors or a double
harvest lowers prices by 29–42% in two weeks. For a few days it then pays to park the gear. Prices come back within
a year. It is a dip, not a spiral.

It fails under two conditions:

1. **The money lasts fewer days than the crisis.** With 27 days of consumption in circulation, a two-week stop
   takes half.
2. **Charging cannot increase.** At 50 the capacity exists, but the concept gives Meridian no rule to use it. At
   5,000 it does not exist.

Hoarding a third of income is harmless at 50 and gives a slow, continuing deflation at 5,000.

## Proposals

Four at most. Each proposal has alternatives to choose between.

| # | Proposal | Alternatives | What the model says |
|---|---|---|---|
| 1 | **Write Meridian's charging rule.** The concept does not say how much Meridian charges, and the cost does not hold back. | **A.** Meridian charges to hold the price level still. That is Meridian's mission and the reason for the seal. **B.** Charging follows the market, as the text hints today. **C.** Meridian holds back so that cells are worth a lot. | A handles the siege at 50 (0.96). B gives 30% dips. C gives deeper dips and prices that do not come back (0.78–0.89 a year after). |
| 2 | **A buffer for the peak.** At 5,000 the capacity is 1.22 times the average. | **A.** Meridian keeps a stock of charged cells of about ten days of consumption, filled in calm seasons and released when cells become dear. **B.** The megacity builds reactors for the peak instead of the average: double capacity, standing still most of the year. **C.** More money in circulation, so that a crisis takes a smaller part: twice as much as today. | A holds siege and blockade at both sizes (0.86–0.96), but not a double harvest. C gives the blockade 0.80. B has not been run; the economy model warned of reactors that no one needs (finding 10). |
| 3 | **Say that an account credit is a cell in the vault.** | **A.** Full cover: every credit is a cell that stays, and Meridian may not burn it. Follows from the rule on sources. **B.** At least half in the vault, and a queue for withdrawals when it runs out. **C.** Meridian may lend freely, and a bank run becomes an event in the world. | With A or B nothing happens during a blockade. With a fifth, withdrawals are denied for 15–35 days. C breaks 3.5. |
| 4 | **Let the build-out follow the charging, not the consumption**, so that saving gives new capacity. | **A.** The megacity's rule for a new reactor step (at 85%) is measured on what is charged, savings included. **B.** The shipping line sells charged cells from the cluster's other worlds when cells are dear here, so that the ship becomes a valve for money. **C.** Let it be: saving gives slow deflation, and whoever saves gains from it. | At 5,000 hoarding lowers prices to 0.79 and further with Meridian at the ceiling. A and B have not been run. The ship today is too small (0.3% of consumption) for B to work without a larger cargo hold for cells. |

## Limitations

- **All numbers are assumptions.** The money held (27 days of consumption) and the profit per cycle in particular
  carry the verdict, and neither can be known before the game exists.
- **The economy is a single pot.** The megacity, the wilderness, the NPC actors and the players have no treasuries
  of their own. A crisis that hits the town and the wilderness differently is not visible.
- **The price level is a single figure.** Cells in the wilderness and credits in the town have the same value in the
  model. In the game they may differ, especially during a blockade.
- **The megacity does not build out during the year.** The capacity is fixed. The economy model counted on a new
  reactor step in three weeks, which would soften the hoarding over several months but not a crisis of two weeks.
- **The players' behavior is mine.** How much money people hold, when they park and how they save are reasonable
  guesses. What is fun, and who stops playing during a crisis, cannot be counted.
- **The double harvest mixes two things.** More goods lower prices with any money. The siege is the pure test of
  the fuel.
- **The model is run, not reviewed.** No one else has read the code.

## Recalculation after the owner's decisions

The owner has decided four rules (game concept 8.2 and 4.5). Meridian charges to hold the price level still.
Meridian has a stock of charged cells for ten days of consumption. An account credit is a cell in the vault. And now
also: **the rule for a new reactor step counts what is charged toward the money, not only what is burned.** The last
is counted here, in part H of the model. One step gives 50,000 cells a day and takes 21 days to build, one at a time
(`economy_model2.py`). The megacity builds when the year's average of what Meridian wants to charge reaches 85% of
the capacity. The players save for four years and then stop. These are still assumed numbers, not a measurement.

**Verdict for the saving rule: Partly.** It removes the dip from saving up to a third of income. But it builds
reactors that then stand still, and it does not protect against the saved money coming back.

At 5,000 players:

| Saving rate | Rule | P min | Days below 0.95 | Steps built | Capacity used when the saving has stopped | P max if the pile is withdrawn in a year |
|---|---|---|---|---|---|---|
| A sixth | old (only burned) | 0.98 | 0 | 0 | 85% | – |
| A sixth | new | 0.98 | 0 | 3 | 72% | 1.06 |
| A third | old | 0.78 | 115 | 0 | 85% | – |
| A third | new | 0.98 | 0 | 5 | 65% | 1.28 |
| Half | old | 0.68 | 198 | 0 | 85% | – |
| Half | new | 0.92 | 15 | 8 | 57% | 1.82 |

The build time decides how long the dip lasts. P min / days below 0.95 / the stock's lowest, new rule:

| Build time | A sixth | A third | Half |
|---|---|---|---|
| 21 days | 0.98 / 0 / 84% | 0.98 / 0 / 39% | 0.92 / 15 / 0% |
| 42 days | 0.98 / 0 / 76% | 0.98 / 0 / 9% | 0.79 / 107 / 0% |
| 60 days | 0.98 / 0 / 65% | 0.93 / 7 / 0% | 0.75 / 167 / 0% |

With all four rules against the three decisions without the new one (P min, steps built, capacity used the year
after):

| Case at 5,000 | Three decisions | All four |
|---|---|---|
| Ordinary year | 0.98, 0 steps, 85% | 0.98, 1 step, 80% |
| Siege | 0.87, 0 steps, 85% | 0.89, 4 steps, 68% |
| Blockade | 0.86, 0 steps, 85% | 0.87, 2 steps, 76% |
| Double harvest (intended) | 0.62, 0 steps, 85% | 0.62, 5 steps, 65% |

At 50 players nothing happens. Meridian can charge 6.7 times the consumption, so the saving fits and no step is
built. There prices are the same with and without the new rule in all cases.

What the verdict rests on:

- **The stock carries the dip while the megacity builds.** At a third saved, the stock goes down to 39% of its
  target. A siege during those years meets a thin stock.
- **The build time.** With 21 days the rule handles a third. With 60 days a small dip comes (0.93), and at half
  saved the dip becomes 107–167 days long.
- **Nothing lays a step down.** When the saving stops, 3–8 steps stand still, and the capacity is used to 57–72%
  instead of 85%. It is the same thing as the economy model's finding 10.
- **The rule also counts the refilling after a crisis.** That is why it builds after a siege, a blockade and a
  double harvest, and one step already in an ordinary year, because the world sits right at 85%. Prices do not get
  worse anywhere. What gets worse is that the reactors stand still.
- **Meridian can stop charging but cannot remove money.** If the players withdraw a pile of a third during a year,
  prices rise to 1.28. Only fuel destroys cells.

Three alternatives, which can also be combined (tested in part H; none of them is in the concept):

| | Alternative | What the model shows |
|---|---|---|
| A | **Mothballing.** A step that is not needed is mothballed, tested once per year cycle. Bringing it back into service takes the build time. | At a third saved, 1 step is left instead of 5, and 80% of the capacity is used. Prices do not change. |
| B | **Count the saving but not the refilling after a crisis.** The rule measures fuel plus saving. | The same help against saving. After a blockade or an ordinary year nothing is built. After siege and double harvest, 3 steps are built instead of 4 and 5. |
| C | **Uptake.** When the money is more than the price level needs, Meridian takes cells into the stock, by paying out less, and uses them before new charging. | When a pile of a third is withdrawn, prices rise to 1.11 instead of 1.28. At half, 1.20 instead of 1.82. |
