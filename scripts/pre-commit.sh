#!/bin/sh

echo "Running formatter..."

dotnet csharpier .

if [ $? -ne 0 ]; then
    echo "Formatting failed."
    exit 1
fi

git add --update

echo "Pre-commit complete."
