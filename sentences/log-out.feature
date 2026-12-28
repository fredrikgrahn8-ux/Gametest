Feature: Logging out

  Scenario: A step and I stay
    Given my logout counts down
    When I take a step
    Then the countdown goes away and I am still there

  Scenario: I log out in the valley
    Given the preset log-out and me at the silo
    When I press Esc, hold E on "Log out" and stand still
    Then the seconds count down, the other window sees "is leaving" over me, and then I am gone

  Scenario: I come back in the same place
    Given I have logged out at the silo
    When I press E on "Come back"
    Then I stand where I stood, with what I had, and cannot work for thirty seconds

  # CHANGED on 27 December 2026: the plan said "the other goes on with that step", but a step that changes hands starts over.
  Scenario: The step I left is there for the other
    Given I closed the window in the middle of a step at the silo
    When the other holds E at the silo
    Then the other takes over that step, and it starts over

  Scenario: Closing the window is no faster way out
    Given I hold ore at the silo
    When I close the window with the cross
    Then the other window sees me stand there for thirty seconds before I am gone

  Scenario: I start again before I am gone
    Given I closed the window less than thirty seconds ago
    When I start it again
    Then I have the same body, with my ore, and can work at once

  Scenario: The next evening I stand where I stood
    Given both logged out at the silo with ore in the world "ut"
    When I close everything and start the same world again
    Then both stand at the silo with their ore

  # NEW on 27 December 2026, after the owner's answer that a town mends. The others are the plan's.
  Scenario: A town mends me
    Given I was hit outside the town, and my suit is not whole
    When I walk into the town
    Then my suit is whole again

  Scenario: In the town it takes no time
    Given I stand in the town
    When I press Esc and hold E on "Log out", where it says "now"
    Then I am gone at once