Feature: Signature on foot

  Scenario: Standing still far away is not noticed
    Given the preset two-apart, the two players 60 metres apart
    When player 1 stands still
    Then player 1's screen says "Player 2 does not notice you"

  Scenario: Running is heard far away
    Given the preset two-apart
    When player 1 holds Shift and runs towards player 2 for two seconds
    Then player 1's screen says "Player 2 hears you" within a second, and "Player 2 does not notice you" again within a second of standing still

  Scenario: Close up everyone is seen
    Given the preset two-apart
    When player 1 walks up to less than 10 metres from player 2 and stands still
    Then player 1's screen says "Player 2 sees you"
