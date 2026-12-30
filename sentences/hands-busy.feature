Feature: The weapon waits for the hands

  Scenario: The weapon waits for the work
    Given the preset mouse, and player 1 has marked player 2
    When player 1 holds E at the silo and presses 1
    Then no shot goes, key 1 is dark, and the screen says "Not while you work"

  Scenario: Whoever lets go can fire
    Given the preset mouse, player 1 has marked player 2 and holds E at the silo
    When player 1 lets go of E and presses 1 at once
    Then the shot goes
