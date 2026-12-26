Feature: The distress signal

  Scenario: Who falls is helped
    Given the preset outpost-distress and me down
    When I hold E for two seconds
    Then it says "Help is on its way", and after about 20 seconds I wake in the town

  Scenario: The backpack lies where I fell
    Given me awake in the town without ore
    When I walk back and press E at the backpack
    Then it says "You took 500 ore" and "nothing is left"
