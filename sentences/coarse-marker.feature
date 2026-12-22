Feature: A coarse marker

  Scenario: Something is working beyond the ridge before I can see what
    Given the preset ridge-work
    When I stand on the plain facing the ridge
    Then an orange marker says something is working, about 1250 m away, in the direction of the ridge
    And when I walk over the crest, I see a grey box where it was