#!/usr/bin/env python3
"""Destroy the stuck Unity startup splash window (XWayland).
The splash window has the exact title 'Unity' and shares the editor's PID.
Safe to run repeatedly; exits silently if no such window exists.
"""
import time
from Xlib import display

def find(title, attempts=20, delay=0.5):
    for _ in range(attempts):
        d = display.Display()
        root = d.screen().root
        stack = [root]
        while stack:
            w = stack.pop()
            try:
                name = w.get_wm_name()
            except Exception:
                name = None
            if name == title:
                return d, w
            try:
                stack.extend(w.query_tree().children)
            except Exception:
                pass
        d.close()
        time.sleep(delay)
    return None, None

d, w = find("Unity")
if w is not None:
    try:
        w.destroy()
        d.sync()
    except Exception:
        pass
    d.close()