Feature: The silo and a server that falls

  Scenario: The silo survives its server started again
    Given the casing and the lock done
    When cell server 1 is killed and started again
    Then the panel still marks steps 1 and 2 done, and the ore is still there

  Scenario: The work goes on to the end
    Given the silo back after the fall
    When the vessel and the lift are done
    Then the silo stands open with the ore in it, and once the ore is out the lock's repair is shown

  Scenario: The lock stayed broken
    Given the lock broken before the server fell, and the repair shown
    When I read the panel
    Then the lock is still broken

  Scenario: The steps done stay when another server takes over
    Given the casing and the lock done
    When cell server 1 is killed and stays away
    Then the panel still marks steps 1 and 2 done

  Scenario: A half step is done over by another hand
    Given a part of the vessel done in one window, while cell server 1 is away
    When I hold F in the other window
    Then the vessel starts from the beginning there

  Scenario: The work can be finished while the server is away
    Given cell server 1 still away
    When the vessel and the lift are done, the ore taken out and the safe repair done
    Then the lock is mended, and it is not what it was
