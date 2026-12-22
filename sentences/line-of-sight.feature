Feature: Line of sight

  Scenario: Behind the ridge the buoy loses me
    Given the preset ridge-buoy
    When I walk east over the crest
    Then the post behind me goes dark a moment after I am over
    And it does not blink while I walk along the crest