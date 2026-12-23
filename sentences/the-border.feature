Feature: The border between two cell servers

  Scenario: A player walks across the border while the other watches
    Given two players 10 m apart, on either side of the line on the ground
    When the one on cell server 1 walks across the line and back, watched from the other window
    Then the corner changes to cell server 2 and back, and neither window shows a stop, a jump, a blink or a double

  Scenario: The border moves past two players standing still
    Given both players standing near the line
    When forty bots crowd one side
    Then the line on the ground moves past the players, and neither window shows a stop, a jump, a blink or a double

  Scenario: A frozen cell server is replaced, and its players play on
    Given a player on cell server 1
    When cell server 1 is frozen
    Then that player stands still for a few seconds at most, and then moves again on cell server 2
