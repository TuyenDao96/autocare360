## ADDED Requirements

### Requirement: Revenue reports
The system SHALL provide revenue reports filterable by branch, technician, service type, and time period.

#### Scenario: Revenue by branch per month
- **WHEN** a SuperAdmin requests revenue report for the current month grouped by branch
- **THEN** the system returns total revenue, order count, and average order value per branch

#### Scenario: Revenue by technician
- **WHEN** a BranchManager requests revenue by technician for their branch
- **THEN** the system returns revenue attributed to each technician (from their assigned orders)

#### Scenario: Revenue by period (day/week/month/year)
- **WHEN** a user requests revenue with period=monthly and date range
- **THEN** the system returns revenue aggregated by month within the range

### Requirement: Technician KPI
The system SHALL provide technician performance metrics: orders completed, average completion time, revenue generated.

#### Scenario: View technician KPI dashboard
- **WHEN** a BranchManager views technician KPIs for the current month
- **THEN** the system shows per-technician: orders completed, avg hours from Assigned to Completed, total revenue

#### Scenario: KPI comparison across months
- **WHEN** a user requests KPI for a date range spanning multiple months
- **THEN** the system returns monthly breakdown for trend analysis

### Requirement: Inventory reports
The system SHALL provide inventory analytics: total stock value, most-used parts, reorder suggestions.

#### Scenario: Stock value report
- **WHEN** a user requests inventory value for a branch
- **THEN** the system returns total value (quantity * default_price) per part and grand total

#### Scenario: Most used parts
- **WHEN** a user requests top parts by usage for a period
- **THEN** the system returns parts ranked by quantity consumed in repair orders

#### Scenario: Reorder suggestions
- **WHEN** a user requests reorder suggestions
- **THEN** the system returns parts where current stock is below threshold, with suggested reorder quantity (based on average monthly usage)

### Requirement: Customer reports
The system SHALL provide customer analytics: new vs returning, top customers by revenue.

#### Scenario: New vs returning customers
- **WHEN** a user requests customer report for a period
- **THEN** the system returns count of first-time customers vs customers with prior orders

#### Scenario: Top customers by revenue
- **WHEN** a user requests top customers
- **THEN** the system returns customers ranked by total spend, with order count and last visit date

### Requirement: Dashboard overview
The system SHALL provide a dashboard with key metrics and charts for BranchManager and SuperAdmin roles.

#### Scenario: SuperAdmin dashboard
- **WHEN** a SuperAdmin views the dashboard
- **THEN** the system shows: total revenue (all branches), orders today/this week/this month, active repair orders by status, low-stock alerts count, revenue trend chart

#### Scenario: BranchManager dashboard
- **WHEN** a BranchManager views the dashboard
- **THEN** the system shows the same metrics but scoped to their branch only
