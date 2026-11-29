# 0003. The scope is viewing users and roles, and assigning roles

- **Status:** Accepted
- **Date:** 2026-11-28

## Context

The app manages one Auth0 tenant through the Management API. That API can do far more than the owner needs: create, edit, block and
delete users, and create, edit and delete roles and their permissions. Every extra operation needs a wider Management scope and adds risk
to a tenant that real people sign in to.

## Decision

The app does four things: view users, view roles, assign roles to a user, and unassign roles from a user. It does not create, update,
block or delete users, and it does not create, update or delete roles or role permissions. Unassigning removes a Role assignment, never the Role.

The feature slices depend on app-owned ports that expose only those reads and role assignment, never SDK types. The Auth0 work starts only
after the rest of the integration plan is done.

## Consequences

- The M2M application gets only the Management scopes these calls need. Assigning and removing a user's roles needs `update:users`
  and/or the `*:role_members` scopes (`create:role_members`, `delete:role_members`), to be settled on the dev tenant before S0 sign-off.
- Management scopes are coarser than the four operations, so whatever set is granted, the ports, not the scope, are what hold the app to
  viewing and assignment.
- An architecture test should pin the ports to read calls and role assignment, so a write operation can't be added by accident.
- Any wider feature needs a new ADR that replaces this one.
