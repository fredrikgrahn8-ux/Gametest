Feature: Packing, sharing and leaving the silo's work

  Scenario: I wish I had packed the other tool
    Given the preset silo-pack, and only the breaching tool packed
    When the casing binds
    Then it says that the cutting torch is not packed, and the step is done over

  Scenario: One press of H swaps the tools, and the work waits
    Given both tools packed, and the casing binding
    When I press H
    Then the tools are swapped in four seconds, and the work and the countdown stand still meanwhile

  Scenario: The other tool answers
    Given the tools swapped
    When I press the right ability
    Then the disturbance is answered

  Scenario: My friend goes on where I stopped
    Given the preset silo-two, step 1 done by me and step 2 half done
    When my friend works the silo
    Then step 1 is still done, and the half step is done over

  Scenario: My friend finishes the job I began
    Given that
    When my friend works on, and we lift together
    Then both windows show all four steps done

  Scenario: My own half step waits for me
    Given a step I have begun
    When I walk away and come back
    Then I go on from where I was

  Scenario: One key does it all safely
    Given the preset silo-safe, and no one near
    When I press K and let go of every key
    Then the work goes on by itself while I look around

  Scenario: It stops when something happens
    Given the job doing itself safely
    When a disturbance counts, or someone comes near enough to hear
    Then it stops and says why, and goes on only when I press K again

  Scenario: It takes the job to the lift
    Given the job doing itself safely
    When I answer what disturbs it
    Then it goes on to the lift, where a second hand is needed, and no ore is lost
