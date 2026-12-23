Feature: Cancelling an order
  A customer can change their mind. The shop then gets the goods back.

  Background:
    Given a "Keyboard" costs 49.90 and 10 are in stock
    And a customer has ordered 3 "Keyboard"

  Scenario: Cancelling an order puts the stock back
    When the customer cancels the order
    Then the cancellation is accepted
    And 10 "Keyboard" are left in stock

  Scenario: An order cannot be cancelled twice
    Given the customer has cancelled the order
    When the customer cancels the order
    Then the cancellation is refused because the order is no longer placed
    And 10 "Keyboard" are left in stock
