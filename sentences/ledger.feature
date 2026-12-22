Feature: The ledger

  Scenario: The sum of all that exists equals sources minus sinks
    Given the bot check, with thirty bots and cellserver-1 frozen for 8 seconds and replaced
    When the cell servers have booked changes for the bots
    Then the line says "holds", and the number of duplicates refused is above zero