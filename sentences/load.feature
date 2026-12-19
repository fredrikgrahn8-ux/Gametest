Feature: Load on one cell server
  Scenario: Three hundred bots on one cell server
    Given the cluster of the pull request on the development machine
    When I send three hundred bots at it from the target machine for ninety seconds
    Then I read the time per turn, the longest pause and the bandwidth per client, and none of the three is past its ceiling
