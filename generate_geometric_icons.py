"""Dependency-free, deterministic original geometric app icon (no external images).
This script is distributed under the MIT License with the rest of the source.
"""
import struct,zlib
from pathlib import Path
ROOT=Path(__file__).resolve().parent/'extension'/'icons'
def chunk(kind,data):
    return struct.pack('>I',len(data))+kind+data+struct.pack('>I',zlib.crc32(kind+data)&0xffffffff)
def color(x,y):
    # Abstract three horizontal shelf/book lines on a rounded purple tile.
    border=0.07; corner=.15
    if not(border<=x<=1-border and border<=y<=1-border):return (0,0,0,0)
    cx=min(max(x,border+corner),1-border-corner)
    cy=min(max(y,border+corner),1-border-corner)
    if (x-cx)**2+(y-cy)**2>corner**2:return (0,0,0,0)
    dark=(41,31,67,255); accent=(193,166,255,255); mint=(149,227,185,255)
    if .24<=x<=.31 and .25<=y<=.75:return accent
    if .32<=x<=.77 and (.25<=y<=.36 or .45<=y<=.56):return accent
    if .32<=x<=.77 and .65<=y<=.76:return mint
    return dark
for size in [16,32,48,128]:
    rgba=b''.join(b'\x00'+b''.join(bytes(color((x+.5)/size,(y+.5)/size)) for x in range(size)) for y in range(size))
    png=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',size,size,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(rgba,9))+chunk(b'IEND',b'')
    (ROOT/f'{size}.png').write_bytes(png)
