Feature: The silo's work

  Scenario: A silo stands beside me
    Given the preset silo-tools
    When I look to my right
    Then a grey box labelled "silo" stands there, and I cannot walk through it

  Scenario: I read the job before I touch it
    Given me beside the silo
    When I read the panel
    Then it shows four steps with their seconds, how far each is heard and felt, three ways, and what each costs in ore

  Scenario: Q changes the way
    Given me beside the silo
    When I press Q
    Then the way changes between safe, quiet and fast, and the times and the price with it

  Scenario: Quiet takes long and is not heard
    Given quiet chosen
    When I hold F
    Then the seconds count, and the buoy stays dark

  Scenario: I let go, look around, and go on from where I was
    Given a step begun
    When I let go, turn the view and hold F again
    Then the step goes on from where it stood

  Scenario: Fast is heard, and what is done is kept as a share
    Given a step begun in quiet
    When I change to fast
    Then the same share of the step is done, and the buoy hears me

  Scenario: From too far away nothing counts
    Given the other window, at its own place
    When I hold F
    Then it says "too far from the silo to work"

  Scenario: The tool in hand gives two abilities
    Given a tool in hand
    When I change to the other tool
    Then two other abilities stand on the screen

  Scenario: The wrong tool cannot answer the casing
    Given fast chosen and the breaching tool in hand
    When the casing binds on the cut
    Then nothing I press answers it, and the step is done over

  Scenario: The right tool answers the casing
    Given fast chosen and the cutting torch in hand
    When the casing binds and I press Cool the Cut
    Then it is answered, and the step is done in its own time

  Scenario: The lock counts toward an alarm, and the right tool answers it
    Given fast chosen and the breaching tool in hand
    When the lock counts and I press Freeze the Counter
    Then it is answered, and no alarm sounds

  Scenario: Unanswered, the alarm goes off and is heard
    Given fast chosen and the cutting torch in hand
    When the lock counts to the end
    Then the alarm sounds, and the buoy hears it for about a minute

  Scenario: Quiet, nothing disturbs the lock
    Given the lock next
    When I choose quiet
    Then the panel says that nothing disturbs it

  Scenario: Fast loses a tenth of the ore, and I was told
    Given fast chosen
    When the vessel is done
    Then 900 of 1000 ore are left, and the loss is booked once

  Scenario: The price is that of the way the step is finished in
    Given the vessel begun in fast
    When I change to safe before it is done
    Then no ore is lost
