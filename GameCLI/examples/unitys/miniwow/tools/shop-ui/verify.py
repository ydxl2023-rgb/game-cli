"""Verify the complete shop export when called through the original CLI."""
import argparse
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'shop-market-system'))
from configure import verify

parser = argparse.ArgumentParser()
parser.add_argument('--output', type=Path, required=True)
verify(parser.parse_args().output / 'json')
