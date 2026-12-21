Feature: A crate

  Scenario: A crate lies on the ground with the weight its recipe gives
    Given the preset crate-ground
    When I look at the crate in front of me, and at the other player's crate
    Then each is a box on the ground labelled "crate, 5.8 kg", the same in both windows