Feature: Creeping

  Scenario: Creeping is slower, and it wins over running
    Given the test match
    When I hold Ctrl (or the pad's B button)
    Then I creep, clearly slower than jogging
    And with Shift held as well, I still creep
