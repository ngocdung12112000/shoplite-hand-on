Feature: Placing an order
  Customers can only buy what the shop actually has,
  and large orders are rewarded with a discount.

  Scenario: An order reduces the stock
    Given a "Keyboard" costs 49.90 and 10 are in stock
    When a customer orders 3 "Keyboard"
    Then the order is accepted
    And 7 "Keyboard" are left in stock

  Scenario: Ordering more than is in stock is refused
    Given a "Keyboard" costs 49.90 and 2 are in stock
    When a customer orders 3 "Keyboard"
    Then the order is refused because there is not enough stock
    And 2 "Keyboard" are left in stock

  Scenario: An order of 100 or more gets a discount
    Given the discount is switched on
    And a "Monitor" costs 60.00 and 5 are in stock
    When a customer orders 2 "Monitor"
    Then the order is accepted
    And the customer pays 108.00

  Scenario Outline: The discount starts exactly at 100
    Given the discount is switched on
    And a "Desk" costs <price> and 5 are in stock
    When a customer orders 1 "Desk"
    Then the order is accepted
    And the customer pays <paid>

    Examples:
      | price  | paid   |
      | 99.99  | 99.99  |
      | 100.00 | 90.00  |
      | 150.00 | 135.00 |
