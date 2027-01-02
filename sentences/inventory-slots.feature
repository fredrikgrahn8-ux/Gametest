Feature: Sixteen slots, and what lies in the silo

  Scenario: A thing stays where I put it
    Given the preset silo-two, and both tools in my backpack
    When I press B and drag the cutting torch to the last square
    Then it lies there, also when I have closed the backpack and opened it again

  Scenario: I see what a thing weighs before I press
    Given the backpack open with both tools in it
    When I point at the cutting torch
    Then the line grows shorter, and it says "without this 5.0 kg"

  Scenario: The open silo gives nothing by itself
    Given the preset silo-freed
    When we have lifted together
    Then it says "Open the silo" and "1000 ore" in both windows, and neither backpack has any ore

  Scenario: Shift and a click moves a stack straight over
    Given 1000 ore in the open silo, and an empty backpack
    When I open the silo with E, hold Shift and click the ore
    Then it says "You took 750 ore" and "250 ore left"

  Scenario: And back again
    Given 750 ore in my backpack, and the silo open
    When I hold Shift and click one of my squares of ore
    Then the silo holds 500 ore, and so do I

  Scenario: I take all that fits
    Given 500 ore in the open silo, and both tools in my backpack
    When I open the silo with E and click "Take all"
    Then it says "You took 475 ore" and "25 ore left"

  Scenario: I fetch the rest
    Given 25 ore in the open silo, and no room for it
    When I open the silo with E, drag a tool into it and press E on the ore
    Then it says "You took 25 ore" and "1 thing left"

  Scenario: Take all takes things too
    Given a tool and no ore in the open silo, and room for it in my backpack
    When I open the silo with E and click "Take all"
    Then the tool lies in my backpack, and the silo is empty

  Scenario: I take a part of a stack
    Given 1000 ore in the open silo, and an empty backpack
    When I hold Ctrl and click the ore, type 25, press OK and click in my backpack
    Then it says "You took 25 ore" and "975 ore left"

  Scenario: The slider and the number say the same
    Given the window that asks how many, open on the ore in the silo
    When I drag the slider to one end and then to the other, and press Cancel
    Then the number goes from 725 to 1, the weight follows, and the silo holds as much as before

  Scenario: I put a part back
    Given 25 ore in my backpack, and the silo open with 975
    When I hold Ctrl and click my ore, type 10, press Enter and click in the silo
    Then the silo holds 985 and I have 15

  Scenario: I change my mind
    Given a part of the ore hanging at my pointer
    When I press Esc
    Then nothing hangs there, and the silo holds as much as before

  Scenario: The keys are the window's
    Given the window that asks how many is open
    When I press W, B, V and 1
    Then I do not walk, the backpack does not shut, the camera does not change side, and the number becomes 1

  Scenario: What I throw away is gone
    Given a tool in my open backpack
    When I drag it to "throw away" and click "Confirm"
    Then it is gone from my backpack, and nothing lies on the ground
