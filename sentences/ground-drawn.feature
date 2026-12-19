Feature: The ground drawn
  Scenario: From the ridge to the valley floor
    Given "Walk the ground" in the start menu, the spacing 1 m
    When I walk from the ridge down to the valley floor, and again at 1.5 m and at 2.3 m
    Then the frames a second stay at 30 or more all the way, and I say whether the ground at 2.3 m looks like ground up close
