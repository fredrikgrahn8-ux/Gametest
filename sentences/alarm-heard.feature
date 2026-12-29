Feature: The alarm is heard by all at the silo, and no work is heard without a server

  Scenario: The work goes silent while the server is gone
    Given one of us working at the casing
    When the server falls, and another takes over
    Then the work breaks off when the screen says that the server is silent, and is heard again after

  Scenario: I hear the alarm that my comrade sets off
    Given my comrade working the lock, and me beside the silo with my hands free
    When the lock counts to its end
    Then I read that I hear an alarm, I hear it from the silo, and it is clearly weaker after my first steps away
