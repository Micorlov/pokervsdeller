from pathlib import Path
for name in ('DealerArms','DealerActor','DealerMotion'):
 p=Path('Assets/Game/'+name+'.cs')
 s=p.read_text().replace('Time.unscaledTime','DealerReview.Clock').replace('Time.unscaledDeltaTime','(1f/30f)').replace('voice.isPlaying','DealerReview.Speaking').replace('(float)voice.timeSamples/voice.clip.frequency','DealerReview.Seconds')
 p.write_text(s)
p=Path('Assets/Game/PokerApp.cs')
s=p.read_text()
entry='        void Start()\n        {'
assert s.count(entry)==1, 'PokerApp bootstrap has changed'
s=s.replace(entry,entry+'''
            gameObject.AddComponent<DealerReview>();
            enabled=false;
        }
        void NormalStart()
        {''')
p.write_text(s)
