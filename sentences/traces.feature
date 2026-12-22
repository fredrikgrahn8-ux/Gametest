Feature: Traces

  Scenario: Rain takes the track
    Given the preset trail-rain
    When I run west in one window and follow in the other
    Then footprints lie along the path
    And they are gone after three minutes