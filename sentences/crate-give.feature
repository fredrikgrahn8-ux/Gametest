Feature: Giving a crate

  Scenario: I give a crate to a friend and it is in one backpack, never two and never none
    Given the preset crate-give
    When I pick up the crate and give it to the other player
    Then the crate is in the other player's backpack and not in mine, and it is not on the ground

  Scenario: A crate someone carries cannot be taken
    Given the preset crate-give
    When one player has picked up the crate and the other presses pick up
    Then the other is told "out of reach", and the crate stays with the first player
