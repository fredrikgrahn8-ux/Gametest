Feature: Sixteen slots, and what the lift gives

  Scenario: A thing stays where I put it
    Given the preset silo-two, and both tools in my backpack
    When I press B and drag the cutting torch to the last square
    Then it lies there, also when I have closed the backpack and opened it again

  Scenario: I see what a thing weighs before I press
    Given the backpack open with both tools in it
    When I point at the cutting torch
    Then the line grows shorter, and it says "without this 5.0 kg"

  Scenario: The lift gives me what fits
    Given the preset silo-freed, and both tools in my backpack
    When we have lifted together
    Then it says "You took 475 ore" and "25 are left: too heavy"

  Scenario: I fetch the rest
    Given 25 ore in the open silo, and no room for it
    When I open the silo with E, drag a tool into it and press E on the ore
    Then it says "You took 25 ore" and "1 thing left"

  Scenario: What I throw away is gone
    Given a tool in my open backpack
    When I drag it to "throw away" and click "Confirm"
    Then it is gone from my backpack, and nothing lies on the ground
