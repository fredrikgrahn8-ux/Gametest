Feature: The body shares the turn

  Scenario: The shoulders come along
    Given a person at the jog, seen from behind, with nobody marked
    When I hold D, and then A
    Then the hips turn first and the shoulders follow some of the way, and he looks like one body and not like legs under a stiff back

  Scenario: He leans into it
    Given the same person, standing
    When I jog ahead, let go, and then jog in a curve with the mouse
    Then he leans forward as he starts, back as he stops, and inward in the curve, and never so that he seems to fall

  Scenario: I aim at a jog
    Given the other is marked and my aim on him has begun
    When I jog with D, A, W and S
    Then the weapon is at the eye all the time and points at him, with both hands on it, while the legs step the way I go

  Scenario: The other does the same
    Given both windows, and the other has me marked
    When the other jogs to the side and stops
    Then I see him aim, turn and lean just as I see my own person do
