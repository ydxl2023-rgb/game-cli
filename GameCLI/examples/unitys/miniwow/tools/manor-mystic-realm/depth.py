"""Independent route to the configured gate using visible tile types only."""
import heapq
from explore import Explore, main


def path(run):
    queue=[(0,[],run['curPos'])]
    visited=set()
    while queue:
        cost,steps,i=heapq.heappop(queue)
        if i in visited:
            continue
        visited.add(i)
        if run['cells'][i]['nodeType']==2:
            return steps
        for j,c in enumerate(run['cells']):
            if abs(i//5-j//5)+abs(i%5-j%5)!=1:
                continue
            risk={3:7,4:3,6:25,7:-2,8:1}.get(c['nodeType'],0)
            heapq.heappush(queue,(cost+3+(risk if c['status']==1 else 0),steps+[j],j))
    raise AssertionError('exit unreachable')


class Depth(Explore):
    def representative(self):
        self.arguments.deadline=float('inf')
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        with self.video('depth'):
            self.resume_map()
            while self.run_state()['mainId']==1:
                run=self.run_state()
                if run['cells'][run['curPos']]['status'] in (3,4):
                    self.tap('cancelBtn')
                level=run['level']
                for pos in path(run):
                    self.walk(pos)
                    r=self.run_state()
                    if r['level']==level and r['cells'][pos]['status'] in (3,4):
                        self.tap('cancelBtn')
                    assert r['ap']>0
                if level==10:
                    self.battle(False)
                    break
                assert self.run_state()['level']==level+1
            self.picture('after-gate')
            self.mark('gate-return')
            self.tap('closeBtn','Main')
            self.tap('cancelBtn')
            self.leave()
        self.restart()


if __name__=='__main__':
    main(Depth)
