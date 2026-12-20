Feature: Weather and time of day

  Scenario: The same walk succeeds in fog and fails on a clear night
    Given the preset buoy-fog
    When I walk past the valley post
    Then the buoy does not notice me
    And with the preset buoy-night, the same walk is heard