Feature: A lamp runs a cell down

  Scenario: Switching the lamp on burns the cell
    Given the preset lamp-valley
    When I pick up the pack ahead and switch the lamp on
    Then the watt-hours left fall by one each second

  Scenario: A run-down cell stops the lamp
    Given the lamp burning the pack
    When I wait half a minute
    Then the screen says "lamp: out, the cells are empty"

  Scenario: The lamp lights again from the next cell
    Given the pack run down
    When I pick up the cassette behind me
    Then the lamp lights again by itself

  Scenario: Switching the lamp off stops the burning
    Given the lamp on
    When I switch it off
    Then the lamp line goes and the numbers stop falling

  Scenario: The ledger falls by exactly what the lamps burned
    Given the bot check
    When I read its last lines
    Then the burned line and the ledger line end "holds", and the last line is "bot check: green"
