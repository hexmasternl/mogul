## REMOVED Requirements

### Requirement: Tree view in the Research panel

**Reason**: Showing the whole tree takes away the surprise of discovering what comes next (issue #107). The tree stays in the data file and still decides availability.
**Migration**: The Research panel lists the available projects instead (`research-panel` "Project cards").

### Requirement: Node display

**Reason**: There are no node boxes any more.
**Migration**: Each available project is a row in the Research panel list with its progress and switch (`research-panel` "Project cards").

### Requirement: Pan and zoom

**Reason**: Without the tree graph there is nothing to pan or zoom; the list scrolls.
**Migration**: The Research panel scrolls when its content doesn't fit (`research-panel` "Panel layout and input").

### Requirement: Selecting a node opens its details

**Reason**: Every row already shows the details the card held (description, unlocks, progress, estimate), and the switch replaces Research and Queue.
**Migration**: Use the row and its switch (`research-panel` "Project cards", "Research switch per project").

### Requirement: Keyboard reaches the tree

**Reason**: The tree is gone.
**Migration**: Focus navigation reaches every row's switch (`research-panel` "Panel layout and input").
