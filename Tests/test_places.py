import json,unittest
from pathlib import Path
root=Path(__file__).resolve().parents[1]
class Places(unittest.TestCase):
 def test_expanded_photo_catalogue(self):
  places=json.loads((root/'Assets/FunCourt/Resources/places.json').read_text('utf-8'))['places']
  self.assertGreaterEqual(len(places),50)
  self.assertEqual(len(places),len({p['id'] for p in places}))
  self.assertTrue(any(p['id']=='ltu-chunan' for p in places))
  for p in places:
   self.assertTrue(23.8 < p['latitude'] < 24.6)
   self.assertTrue(120.4 < p['longitude'] < 121)
   self.assertTrue(p.get('photoSource','').startswith('https://'),p['name'])
   self.assertTrue((root/'Assets/FunCourt/Resources'/('PlacePhotos/'+p['id']+'.jpg')).exists(),p['name'])
if __name__=='__main__':unittest.main()
