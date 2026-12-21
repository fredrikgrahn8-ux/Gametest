Feature: Dusk

  Scenario: Dusk falls together
    Given the preset dusk and two windows
    When the sun goes down
    Then dusk falls at the same moment in both windows

  Scenario: Night is dark but playable
    Given the preset night
    When I look around
    Then the sky and the ground are dark, but I can still see the ground and the other player