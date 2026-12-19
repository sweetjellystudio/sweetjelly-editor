#   Inspector showcase

Import this sample from Package Manager, then use **Assets > Create > SWeetJelly > Editor > Inspector Showcase**. Select the asset to edit native UI Toolkit tabs, groups, conditions, sliders and buttons. Duplicate the asset and select both to exercise multi-object actions and Undo. Give the two assets different `advanced` values: conditional fields stay visible but disabled.

Changing `speed` invokes `OnSpeedChanged` only for assets whose value changed. Buttons record serialized object state for Undo; arbitrary file or external side effects in your own methods are your responsibility.

##  List Showcase

1.  Create **Assets > Create > SWeetJelly > Editor > List Showcase**. Expand Morning and set its title to Evening. Both rows should be flagged. Change it to Night and check that both warnings disappear.
1.  Search for Night. Change Strength while filtered. Clear the search and use **Up** or **Down**, then Undo. Click **+** to add a fresh row. Use **Show** to find a missing title.
1.  Add a Shared slot, link an Inspector Showcase asset and expand **Edit original**. Check that changing its speed updates that asset. **Remove** unlinks the slot and preserves the asset. Undo restores the link.
1.  Select two List Showcase assets. Scalar controls stay editable and the lists explain why one owner must be selected.

The runtime sample assembly references only the attributes. The custom Inspector lives in its own Editor-only assembly. TMP conversion and atlas generation remain Editor tools. Use disposable assets when trying them out.
