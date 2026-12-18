Feature: The carbine on the test bench

  Scenario: A slider moves one part
    Given the test bench with the carbine, all sliders at the middle
    When I drag "barrel length" from its shortest to its longest
    Then only the barrel grows, and the overall length beside it goes from 78 to 94 cm

  Scenario: The locked recipes are the ones on the telephone
    Given the test bench with the carbine
    When I press "Sheet"
    Then I see the same twenty carbines as on the sheet in the pull request's comment, in the same order

  Scenario: A hundred at random
    Given the test bench with the carbine
    When I press "Random"
    Then a hundred carbines stand side by side within five seconds, and none has a part floating free