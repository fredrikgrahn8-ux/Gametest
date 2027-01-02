Feature: The silo for two, and its lock

  Scenario: One step has one hand
    Given the preset silo-two
    When both hold F on the first step
    Then one works, and the other is told that another hand is on the silo

  Scenario: After the casing, two steps at once
    Given the casing done
    When both hold F
    Then one works the lock and the other the vessel, at the same time

  Scenario: My friend answers my lock
    Given both working
    When the lock counts and my friend presses the right ability
    Then it is answered, and no alarm sounds

  Scenario: The lift needs two hands
    Given the first three steps done
    When only one holds F
    Then it says that a second hand is needed, and the seconds stand still until both hold

  Scenario: The two that lift take what they want
    Given the lift done, each of us with one tool
    When one takes all that fits, and the other takes the rest
    Then the silo is empty, and what each took is booked for each

  Scenario: A run alone stops at the lift
    Given the preset silo-safe, and the first three steps done
    When I press K
    Then it says that a second hand is needed to lift aboard

  Scenario: Fast through the lock breaks it, and I was told
    Given the preset silo-repair, and fast chosen
    When the silo is opened
    Then the lock is broken, as the panel had said

  Scenario: The lock is mended, and it is not what it was
    Given the lock broken, and the ore taken out
    When I do the three steps of the repair safely
    Then it is 70 of at most 80, and it was at most 100

  Scenario: Mended fast, it is worse
    Given the lock broken, and the ore taken out
    When the three steps are done fast
    Then it is 50 of at most 50
