Feature: A killed or frozen cell server is replaced

  Scenario: I carry a crate on cell server 1
    Given the preset kill-carry
    When I pick up the crate
    Then the backpack line shows it, and the screen says cell server 1

  Scenario: A killed cell server is replaced and nobody is put back
    Given the first window carrying the crate
    When I kill cell server 1 and walk
    Then the player stands still for a few seconds and walks on, on cell server 2, with the crate as before

  Scenario: The save was loaded
    Given cell server 1 killed
    When I read what the script printed
    Then it says that the save was loaded and that both players were taken up

  Scenario: Nothing about the crate was lost
    Given cell server 1 killed and replaced
    When I give the crate to the other player and get it back
    Then both work as before

  Scenario: A frozen server's booking is refused
    Given the first window carrying the crate
    When I freeze cell server 1 and make the last press that gives the crate to the other player while the window stands still
    Then after the freeze I still carry the crate in both windows

  Scenario: The bot check finds nothing lost and nothing booked by a replaced server
    Given the bot check, in the small and the full form
    When I read its last lines
    Then nothing is lost, a woken server has booked nothing, and the last line is "bot check: green"
