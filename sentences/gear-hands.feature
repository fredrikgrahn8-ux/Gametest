Feature: The breaching tool, the test suit and the hands

  Scenario: The two boxes are labelled
    Given the preset gear-valley
    When I look at the boxes
    Then their labels read "breaching tool, 5.0 kg" and "test suit, 8.3 kg"

  Scenario: A tool picked up lies in the backpack
    Given the preset gear-valley
    When I pick up the breaching tool
    Then the screen says "in the backpack: breaching tool" and that my hands are empty

  Scenario: I take a tool in hand in a few seconds
    Given the breaching tool in the backpack
    When I press H
    Then after three seconds the tool is in my hand

  Scenario: H again puts it back
    Given the breaching tool in hand
    When I press H again
    Then after three seconds it is in the backpack

  Scenario: It goes on while I walk, and a second press is busy
    Given the breaching tool in the backpack
    When I press H and walk, and later press H twice quickly
    Then the tool still comes in hand, and the second quick press says "busy with another"

  Scenario: Two things weigh together
    Given the breaching tool in the backpack
    When I pick up the test suit
    Then the backpack line says "backpack 13.3 of 30 kg, 2 of 16 slots"

  Scenario: What I wear is not in the backpack
    Given both in the backpack
    When I press U
    Then after ten seconds the suit is worn and only the tool weighs in the backpack
