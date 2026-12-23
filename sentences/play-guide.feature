Feature: The play guide

  Scenario: The page keeps what I have done
    Given the guide open on my telephone, and a step ticked
    When I close the page and open it again
    Then the step is still ticked

  Scenario: The reply follows my answers
    Given a sentence answered on the page
    When I look at the reply at the bottom
    Then its line says what I answered
