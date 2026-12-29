Feature: A loaded backpack

  Scenario: A full backpack is heard farther out
    Given the preset buoy-load, both windows 100 m east of the valley buoy, each with a crate of 27.5 kg one metre ahead
    When I walk west towards the buoy with an empty backpack, and then again with the crate
    Then the buoy's top lights farther out with the crate, and the channel panel shows a higher sound

  Scenario: A full backpack slows me down and I am never put back
    Given the preset buoy-load
    When I walk and run with the crate, then throw it away and do the same
    Then I am a little slower with the crate, as before without it, and never put back
