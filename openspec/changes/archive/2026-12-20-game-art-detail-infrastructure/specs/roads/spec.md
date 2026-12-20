## MODIFIED Requirements

### Requirement: Roads look like roads

Built roads and the main road SHALL be shown as a cleared, dark road surface following the ground, with snow banks or edge posts along both sides, in the design system's palette. They MUST keep this look after snowfall, and MUST be clearly told apart from the snow around them at the default camera distance in both the Day and the Night theme. At the look-and-feel level (`docs/look-and-feel.md` §7.13):

- The surface MUST be in the `road-surface` colour with the shared `asphalt` surface detail at real-world scale. It shows a faint centre line, and the two wheel tracks of each lane are slightly darker.
- Snow banks MUST have a rounded cross-section with a wide, shallow skirt into the ground snow. The banks are in the `road-bank` colour, with a dirty grey-brown band along their lower edge on the road side.
- Edge posts MUST be upright road posts in the `road-post` colour, about 1.2 m tall, with a dark top cap and a silver reflector band. The reflector band MUST NOT glow at night.
- The road surface, banks and posts MUST use only the shared materials, with baked or computed shading that is darker where a bank meets the road and where a post meets the ground.

#### Scenario: Built road
- **WHEN** a road is built
- **THEN** it is shown as a 6 m wide cleared surface along its points, with snow banks or edge posts on both sides

#### Scenario: Visible on snow
- **GIVEN** a new game on a snowy map, seen from the default camera
- **WHEN** the scene is shown in the Day theme and then in the Night theme
- **THEN** the main road is clearly visible against the snow in both themes

#### Scenario: Road up close
- **WHEN** a road is viewed from the closest game camera distance in daylight
- **THEN** its surface shows an asphalt texture with a faint centre line, the banks are rounded with a darker, dirty lower edge, and the edge posts show a dark cap and a silver reflector band

#### Scenario: Posts at night
- **WHEN** a road is viewed at 22:00
- **THEN** the edge posts and their reflector bands are lit only like the rest of the scene and do not glow

#### Scenario: Shared materials
- **WHEN** the materials used to draw roads, banks and edge posts are listed
- **THEN** they are the shared detail materials only, and the edge posts are drawn instanced
