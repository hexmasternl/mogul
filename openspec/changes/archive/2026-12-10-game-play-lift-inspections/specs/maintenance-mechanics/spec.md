## MODIFIED Requirements

### Requirement: Jobs

A lift SHALL need a repair when it is broken down. It SHALL need a service when it is closed for safety, when its condition is below 80%, or when it failed an inspection and the required work is not done yet (`lift-inspections`). Each job MUST be claimed by at most one mechanic at a time.

#### Scenario: One mechanic per lift
- **WHEN** two idle mechanics look for work and one lift needs a service
- **THEN** only one of them claims it and the other stays idle

#### Scenario: Failed inspection at Good condition
- **WHEN** a lift at 91% fails its yearly inspection because of its age
- **THEN** it needs a service, and an idle mechanic claims it at their next look for work
