Feature: The economy bots

  Scenario: Two bots play an evening, and the sum holds
    Given nobody playing
    When I write economy and the pull request's number, and wait about eleven minutes
    Then a page opens that says "Summan stämmer", and what came in is as much as what is left and used up

  Scenario: The page tells when a cell is missing
    Given the page of the trial beside it
    When I read its first lines
    Then it says "Summan stämmer inte", that 1.000 cell is missing, and at whom

  Scenario: I see where the cells went
    Given the page of the evening
    When I read it for a minute
    Then I can say who got the most, what was used up, and what is left in the buyer's purse

  Scenario: One alone does not come home paid, and it is said
    Given nobody playing
    When I write economy, the number and -Alone
    Then it says that 0 of 1 came home paid and that the lift takes two, and the sum holds
