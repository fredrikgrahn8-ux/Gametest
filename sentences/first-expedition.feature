Feature: The first expedition

  Scenario: I take the order
    Given the preset evening and me at the board
    When I press E and go a few steps from the board
    Then it says "The order is yours", and what comes next: "Pack at your locker"

  Scenario: Only two things go with me
    Given two things out of the locker with me
    When I press the number of a third
    Then it says "Only two things go with you", and the third stays

  Scenario: No one shoots in town
    Given both of us in town and my lock on the other
    When I press 1
    Then no shot is fired, and it says "No shots in town"

  Scenario: I can see where the town ends
    Given me inside the gate with Alt held
    When I walk out through the gate
    Then "In town, no shots here" changes to "Free land, no one comes to help"

  Scenario: The other comes along
    Given me in the first window
    When I press T and walk out of the town
    Then the other walks some metres behind me all the way, and stops when I stop

  Scenario: I work in both windows at once
    Given me holding E at the silo
    When I press F1, let go of E and work in the other window
    Then the window I left works on, and says "goes on for you"

  Scenario: We share the ore
    Given both at the lift
    When the lift is done, one takes what fits and puts the last square of it back, and the other takes the rest
    Then each of us has 500 ore

  Scenario: The buoy by the silo hears us
    Given 500 ore with each of us and the rain over
    When I walk straight past the buoy at the usual pace
    Then it says "The valley buoy hears you", and on which side it is

  Scenario: Who creeps is not heard
    Given the line of small yellow lights ahead of us
    When I creep through the middle between two of them
    Then no buoy in the line hears either of us

  Scenario: The weather and the light go on
    Given that we went out in rain
    When we walk home from the silo
    Then the rain is over and the sun has set, and I still see where I walk

  Scenario: The order is filled
    Given 500 ore delivered in the first window
    When I deliver 100 more in the second
    Then the first window says that the other player filled my order

  Scenario: The buyer buys for what she has
    Given 400 ore left
    When I press E at the counter until she stops
    Then I get less each time, and in the end she has no cells left and I keep 23 ore

  Scenario: The bank gives out what I own
    Given that I have been paid, and the bank open
    When I press 3, "Take out a cell pack", 1.0 kg
    Then I carry one cell pack more, and there is one cell less on my account
