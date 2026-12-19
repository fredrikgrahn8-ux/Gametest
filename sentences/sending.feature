Feature: What is sent to each player
  Scenario: Three hundred bots get their world
    Given the cluster of this pull request
    When I run "bots <n> 300 -Load"
    Then measurement 1 says each bot got at least 9 world states a second of 10
    And per client down is at most 30 kB/s
  Scenario: A match looks as before
    Given two windows on the match
    When one walks around the other
    Then the other moves smoothly and its place, suit and lock show as before
