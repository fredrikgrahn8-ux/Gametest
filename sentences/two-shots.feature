Feature: The two shots

  Scenario: The brake shoe is low and a half is high
    Given the preset fight-car, one player on each side of the brake shoe in the middle
    When player 2 first stands behind the brake shoe, and then walks behind one of the two halves
    Then player 1 sees player 2 over the brake shoe, and not at all through the half, and neither can walk through them

  Scenario: A fall costs nothing here
    Given the preset fight-car
    When player 1 fires until player 2 falls
    Then player 2's screen says what hit, player 2 stands up at the edge of the place after about six seconds with everything still on, and a little later both are whole

  Scenario: The next fight waits for me
    Given both whole again after a fall
    When nobody walks in
    Then it stays quiet, for as long as we like

  Scenario: The press is answered at once
    Given player 2 locked to 100 % at 20 metres, in the open
    When player 1 presses 1
    Then the flash and the tracer come as I press, and it feels as quick as on the page

  Scenario: Two hits are not the same
    Given player 2 locked to 100 % at 20 metres, in the open and with a whole suit
    When player 1 presses 1 five times, each time as soon as the key is lit
    Then player 2's suit goes down at every press, by 5 to 11 of 100, and I see and hear a graze from a hit that bites

  Scenario: The suit lasts a whole fight, and then the body is hit
    Given player 2 locked to 100 % at 20 metres, in the open, who does not answer
    When player 1 fires with 1 alone until player 2 falls
    Then it takes at least ten shots, and player 2's screen says "damaged" when the suit is spent and "downed" when the body is, each with a sound of its own

  Scenario: The shot is heard where it was fired
    Given player 2 sees player 1 at 20 metres
    When player 1 presses 1
    Then player 2 hears the shot from where player 1 stands, together with the flash

  Scenario: The heavy shot is seen before it comes
    Given both see each other at 20 metres
    When player 1 presses 2
    Then player 2 sees player 1 sink into the stance with the barrel at player 2, hears a rising tone, reads "takes aim", and about a second later the long burst comes

  Scenario: A step breaks it
    Given player 1 has pressed 2 and is taking aim
    When player 1 takes a step before the burst
    Then no burst comes, and key 2 is lit again in about half the usual time

  Scenario: Whoever is hit by the burst can only walk
    Given player 2 jogs
    When player 1's burst hits
    Then player 2 can only walk for about three seconds, and then jogs again

  Scenario: I have time to answer
    Given both fight in earnest
    When I see that the other has stopped to take aim
    Then I have time to do something about it before the burst comes
