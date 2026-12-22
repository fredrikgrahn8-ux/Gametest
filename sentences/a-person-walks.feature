Feature: A person walks

  Scenario: Another player is a person
    Given the test match with two windows
    When I walk and run in one window
    Then in the other I see a person who walks and runs, not a capsule that slides

  Scenario: A person who stops stands still
    Given the test match
    When the other window stops moving, or stops sending
    Then the person stands still within half a second and does not freeze mid-stride

  Scenario: The feet are on the ground
    Given the test match on the slope below the ridge
    When a person stands, walks or runs there
    Then both feet stand on the ground: none floats and none is in the hill