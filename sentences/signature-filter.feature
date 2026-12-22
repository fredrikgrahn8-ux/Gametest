Feature: Only what is noticed is sent

  Scenario: A creeping player is not in the other window at 200 metres
    Given the preset two-far, the two players 200 metres apart
    When I creep towards the other player
    Then the other window shows nothing of me
    And when I run, the other window shows me