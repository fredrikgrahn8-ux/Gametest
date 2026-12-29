Feature: A cassette and its charge

  Scenario: The boxes are labelled with what they are
    Given the preset cells-valley
    When I look at the boxes
    Then two are labelled "cassette, 11.0 kg" and one "cell pack, 1.0 kg"

  Scenario: I hold a cassette and read its charge
    Given the preset cells-valley
    When I pick up the cassette ahead of the first window
    Then the screen says "cells: cassette 10.00 of 10 kWh"

  Scenario: Two cassettes alike each have their own charge
    Given the first window carrying that cassette
    When I pick up the cassette behind me
    Then the screen says "cells: cassette 10.00 of 10 kWh, cassette 7.25 of 10 kWh"

  Scenario: A cell pack shows its charge
    Given the preset cells-valley
    When I pick up the pack in the second window
    Then the screen says "cells: cell pack 0.50 of 1 kWh"

  Scenario: The charge goes with the cassette
    Given the first window carrying both cassettes beside the second
    When I give one to the other player and throw the other away
    Then the given one's charge moves to the other window, and the one thrown away is gone from mine
