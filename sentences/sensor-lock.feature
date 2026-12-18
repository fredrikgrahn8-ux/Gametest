Feature: Marking is locking

  Scenario: A runner can be fully locked
    Given the preset two-apart
    When player 1 presses Tab, and player 2 holds Shift and runs sideways
    Then player 1's screen shows the lock on Player 2 climbing to 100 %

  Scenario: A still target far away cannot be fully locked
    Given the preset two-apart
    When player 1 presses Tab and player 2 stands still
    Then player 1's lock on Player 2 stops at 40 % and stays there

  Scenario: Close up even a still target can be fully locked
    Given the preset two-apart, player 2 walked to 20 metres from player 1 and standing still
    When player 1 presses Tab
    Then player 1's lock on Player 2 climbs to 100 %

  Scenario: Tab again lets go
    Given player 1 has a lock on Player 2
    When player 1 presses Tab again
    Then the lock line disappears from player 1's screen and the ring leaves player 2
