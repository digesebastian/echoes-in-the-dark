# TODO list

# Need to have

## Throwing coin

- [x] v1: throw coin from center of character. Throw a hardcoded distance in front of character.
- [x] Add player state for other scripts to access
- [x] make coin land properly
  - [x] make coin stay a few seconds after landing then disappear
  - [x] Make coin emit a circle of light
- [x] Create throwing bar
  - [x] Bar charges when holding down throw key, then throws when released
  - [x] Control throwing force according to bar
- [x] Add collision for coin

- [] v2
	- [] create curve for thrown coin
	- [x] limit how often/much you can throw coins
	- [x] add graphic showing you cannot throw more coins atm
	- [x] move coin throwing controls to arrow keys
	- [x] Keep charge bar lit
	
	
- [] rock projectile
	- [x] create rock projectile object
	- [x] allow switching between rock and coin
	- [x] make rocks and coins spin
	- [] make coins attract guards more easily
	- [] make coins attract guards for longer

## Footsteps

- [x] v1
- [] v2 
	- [] add individual footsteps instead of pairs
	- [] make sound ripples emanate from each step
	- [] place footstep a bit behind guard

# Nice to have

- [] Add ripples going outwards from sources of light

# Bugs

- [x] Sprinting animation plays all frames even when taking a small step
- [x] Guards sometimes pick points that are not in their list of points
- [x] Stunned guards kill player