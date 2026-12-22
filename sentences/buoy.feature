Feature: The buoy's reach

  Scenario: The reach depends on how you move
    Given the preset buoy-valley
    When I walk away from the buoy
    Then I find the distance at which its top goes dark
    And running, it stays lit farther out

  Scenario: Creeping gets you close
    Given the preset buoy-valley
    When I creep towards the buoy
    Then I get much closer before its top lights than when I walk: about 6 m against about 24 m