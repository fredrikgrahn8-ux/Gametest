Feature: The channels

  Scenario: I see which channel gave me away
    Given the preset buoy-valley
    When I press C and walk up to the post
    Then the panel says sound gave me away to the valley buoy
    And when I creep past 15 m from the post, it says nothing gave me away