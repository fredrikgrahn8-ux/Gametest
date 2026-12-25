"""Where the Python tools of this folder may read and write: a path from the command line goes through `allowed` before it is used.

They are for this repository, for the folder that work beside it lies in, and for what a script puts in the machine's temporary folder. A path that comes out
anywhere else, by its own words, by `..` or by a link, is a mistake or worse, and the tool stops.
"""
import os
import tempfile

HERE = os.path.dirname(os.path.realpath(__file__))
FOLDERS = tuple(os.path.realpath(f) + os.sep for f in (os.path.join(HERE, ".."), os.path.expanduser("~/.cache/gametest-work"), tempfile.gettempdir()))


def allowed(*parts):
    """The path that the parts make up, as it really is; the tool stops when that is not within one of the folders."""
    path = os.path.realpath(os.path.join(*parts))
    if not path.startswith(FOLDERS):
        raise SystemExit(f"{path} is not in a folder that the tools are for: {', '.join(FOLDERS)}")
    return path
