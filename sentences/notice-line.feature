Feature: Who notices you

  Scenario: I read whether the buoy notices me without opening anything
    Given the preset buoy-valley
    When I walk up to the post and then stand still
    Then the line at the top says "The valley buoy hears you" in orange while I walk
    And it turns white and says "The valley buoy does not notice you" a moment after I stop