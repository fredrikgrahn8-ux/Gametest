Feature: Steps all ways

  Scenario: The legs go sideways
    Given a person at the jog, seen from behind
    When I hold D, and then A
    Then hips and legs are turned to where he goes and the feet step that way, and the chest follows some of the way with the weapon he has let down, while the head stays ahead

  Scenario: The legs go on the slant
    Given the same person
    When I hold W and D, and then W and A
    Then the legs go on the slant as well, and nothing snaps when I change from one to the other

  Scenario: The legs go backward
    Given the same person
    When I hold S, then S and D, then S and A
    Then he steps backward, and does not jog ahead while he slides back

  Scenario: No one runs backward
    Given the same person
    When I hold S and Shift, and then W and Shift
    Then he only jogs backward, and runs ahead

  Scenario: The coat closes when I stop
    Given a person who has jogged, seen from behind
    When I let go of the key and wait two seconds
    Then the slit of the coat comes together, and a narrow slit is all that is left of it

  Scenario: The back is whole at the waist
    Given a person seen from behind
    When I jog to the left with A
    Then there is cloth between the back of the jacket and the bedroll, and no black wedge

  Scenario: I aim while I move
    Given my mark on the other, and Ctrl held
    When I creep with D, A, W and S
    Then the weapon stays at the shoulder and points ahead, and the legs step the way I go

  Scenario: Who kneels has the coat over the knee
    Given the silo's shell and lock done
    When I hold E at the ore tank
    Then he goes down on one knee, and the coat lies over the thigh with no leg through it
