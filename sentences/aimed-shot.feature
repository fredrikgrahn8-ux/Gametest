Feature: The aimed shot and the suit

  Scenario: A shot on a full lock takes the suit first
    Given the preset two-apart, player 2 walked to 20 metres from player 1
    When player 1 locks player 2 to 100 % and presses 1 once
    Then both screens show Player 2's suit at 60, and player 2's body unharmed

  Scenario: A half lock does half the damage
    Given the preset two-apart, player 2 standing still 60 metres away
    When player 1 locks player 2, waits until the lock stops at 40 % and presses 1 once
    Then both screens show Player 2's suit at 84

  Scenario: The suit spent, the body goes down
    Given the preset two-apart, player 2 walked to 20 metres from player 1
    When player 1 fires on a full lock until the suit is at 0, and twice more
    Then player 2's screen says "damaged" after the first of those two shots and "downed" after the second, and player 2 can no longer move

  Scenario: Whoever is hit loses lock
    Given both players locking each other at 20 metres, both locks at 100 %
    When player 1 presses 1 once
    Then player 2's lock on Player 1 drops to 70 % and starts climbing again
