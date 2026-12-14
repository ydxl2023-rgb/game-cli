"""Opening joystick and bubble controls, compiled with PartyReviewObserver.

GuideStoryController.Story1_2 leaves the first well untouchable. Follow the
authored path until HomeOpening.CanCollectWater or its natural phase change.
For later bubbles only an offscreen centre permits a gesture. The existing
BeginWalkPointer coroutine releases in finally. Route.hit verifies the ray.
"""
import json
import math
import time


def _walk(r, name):
    def step():
        return json.loads(r.call('PartyReviewObserver', 'OpeningStep', name))

    def released():
        return json.loads(r.call('PartyReviewObserver', 'WalkPointerResult'))

    stuck = 0
    for _ in range(50):
        if name != 'Well' and r.ready(name):
            return
        state = r.wait(step, 'opening control or free joystick area ' + name, 15)
        r.note('stick-' + name, state)
        if state.get('arrived'):
            if state['phase'] not in ('FetchWater', 'CarryWater'):
                raise RuntimeError(f'Unexpected initial well phase {state}')
            return
        if state.get('visible'):
            return
        if not state.get('started'):
            raise RuntimeError(f'No usable opening path for {name} {state}')
        result = r.wait(released, 'Home pointer release', 15)
        r.note('stick-release-' + name, result)
        distance = math.dist(result['before'][::2], result['after'][::2])
        stuck = stuck + 1 if distance < .02 else 0
        if stuck >= 4:
            raise RuntimeError(f'Opening joystick made no progress towards {name} {result}')
        time.sleep(.15)
    raise RuntimeError(f'Opening joystick did not reach {name}')


def fetch(r):
    """Enter the original trigger and let the route verify the completed flight."""
    _walk(r, 'Well')


def go(r, button):
    """Bring a mounted action into view if needed and deliver its verified click."""
    _walk(r, button)
    return r.hit(button)
