Feature: The helmet warns of a lock

  Scenario: A simple helmet warns at half a lock
    Given the preset two-apart, both players in a simple helmet
    When player 1 locks player 2 while player 2 runs
    Then player 2's screen says "Someone is locking you" when player 1's lock passes 50 %, and not before

  Scenario: A sensor helmet warns earlier and says more
    Given the preset two-apart-sensor, player 2 in a sensor helmet
    When player 1 locks player 2 while player 2 runs
    Then player 2's screen says where the lock comes from, how far away and how far it has come, from 30 %

  Scenario: The sensor helmet is itself easier to lock
    Given the preset two-apart-sensor and the preset two-apart, played one after the other
    When player 1 locks a running player 2 in each
    Then the lock reaches 100 % visibly sooner on the player in the sensor helmet
