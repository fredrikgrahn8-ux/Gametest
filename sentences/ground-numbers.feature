Feature: The ground's numbers
  Scenario: Windows and Linux agree
    Given this pull request
    When I open its checks
    Then "ground-same (Windows)" and "ground-same (Linux)" are green and each says 1000 of 1000 points the same
  Scenario: The small world from above
    Given the comment with the telephone pages on this pull request
    When I look at the picture of the ground
    Then I see a ridge, a valley and the border between the two cell servers running through it
