Feature: What is heard and read at the silo is what happens there

  Scenario: The torch goes quiet when the lock is worked
    Given me holding E at the casing, and the torch heard
    When the casing is open and the work goes on to the lock
    Then the torch goes quiet, and I hear the tool for the lock

  Scenario: One who is down without the distress signal is told that they stay down
    Given a world without the distress signal, and my comrade hit until they fall
    When I read the top of their window
    Then it says "You are down" and "You stay down", and nothing of starting the game again
