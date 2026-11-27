# Copilot Instructions

## Project Guidelines
- Unit Data dashboard must restrict authenticated users to records for their own assigned generating station; users must not see other generating stations' data.
- Unit data authorization must use `currentUser.IsAdmin && !currentUser.IsSldc` for administrators to view all unit auxiliary-consumption records, while SLDC users may view only records for their assigned generating station.
- Unit data pages should use one dynamic search field that filters across all displayed columns while typing, and sorting should be available from ⇅ controls beside each column header instead of a separate sort button/form.

## GenMUs Razor Page Requirements
- Ex-Bus Generation must have client-side validation requiring it to be less than or equal to Gross Generation, with a single clear validation message: “Ex-Bus Generation must be less than or equal to Gross Generation.” This validation is front-end only and should provide visible feedback and a warning popup on invalid submission. Avoid exposing generic or duplicate validation messages for this cross-field rule.