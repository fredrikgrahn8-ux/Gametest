Feature: The mouse and the windows

  Scenario: The left button turns the view and not me
    Given the preset mouse, and me standing still
    When I hold the left button, drag until I see my own face, let go and press W
    Then the view stays where I put it, and I walk the way I faced

  Scenario: The right button turns me with the view
    Given the view on me from the front
    When I hold the right button and drag a little
    Then I turn round to face the way I look

  Scenario: I look round while I work
    Given the lift begun, with E held in both windows
    When I hold E and drag, first with the left button and then with the right
    Then the view turns, I stay turned to the silo, and the seconds go on

  Scenario: I point and it says who it is, and a click marks
    Given another player three metres away
    When I point at them and click
    Then it says "Player 2" at the pointer, and they are marked as by Tab

  Scenario: E is for the thing I clicked
    Given two tools on the ground within my reach
    When I click the one that is farther away and press E
    Then that is the one I pick up

  Scenario: Esc closes what is on top
    Given the silo and my backpack open, and nothing marked
    When I press Esc three times
    Then the silo closes, then the backpack, and then "Log out" is shown

  Scenario: Esc lets go of what I marked
    Given another player marked, and no window open
    When I press Esc, and then once more
    Then the mark is gone, and only the second press shows "Log out"

  Scenario: Nothing is thrown away by a key
    Given a thing dropped on "throw away"
    When I press E, and then click "Decline"
    Then it is still in my backpack
