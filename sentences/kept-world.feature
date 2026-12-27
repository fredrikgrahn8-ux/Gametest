Feature: A world that is kept

  Scenario: What we earned is there the next time
    Given both windows have sold ore in the world "prov" and I know their cells
    When I close everything and start the same world again
    Then each window has the cells it had

  Scenario: What I wore I wear again
    Given I wore the suit when I closed
    When I start the same world again
    Then I stand in the town with the suit on

  Scenario: What I carried I carry again
    Given I had a tool in my backpack when I closed
    When I start the same world again
    Then the tool lies in my backpack

  Scenario: The world says which one it is
    Given I have played the world "prov" before
    When I start it again
    Then PowerShell says its name, its day, its evenings and when it was last played

  Scenario: I can begin anew without losing the old one
    Given the world "prov" is there
    When I start it with "-New"
    Then PowerShell says what the old one is put aside as, and both windows begin anew