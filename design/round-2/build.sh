#!/bin/sh
# Puts the logo into the page: src.html -> index.html
cd "$(dirname "$0")" && node -e "const f=require('fs'),i=n=>'data:image/svg+xml;base64,'+f.readFileSync('../../logo/'+n+'.svg').toString('base64');f.writeFileSync('index.html',f.readFileSync('src.html','utf8').replaceAll('@ICON@',i('icon-dark-rounded')).replaceAll('@TINY@',i('icon-tiny')))"
