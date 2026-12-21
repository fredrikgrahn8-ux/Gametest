Feature: Giving a crate

  Scenario: I give a crate to a friend and it is in one backpack, never two and never none
    Given the preset crate-give
    When I pick up the crate and give it to the other player
    Then the crate is in the other player's backpack and not in mine, and it is not on the ground

  Scenario: Two players reach for the same crate, and only one gets it
    Given the preset crate-give
    When both players press pick up at once
    Then one carries the crate and the other is told "someone else has it"
