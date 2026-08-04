#!/bin/bash
# start_api.sh
# Unlocks Bitwarden (if needed), fetches the Puter API Key, and runs the StockAgent.Api

echo "Fetching Puter API Key from Bitwarden..."

# Check if logged in / unlocked. bw status can tell us.
BW_STATUS=$(bw status | grep -o '"status":"[^"]*' | cut -d'"' -f4)

if [ "$BW_STATUS" == "unauthenticated" ]; then
    echo "You are not logged into Bitwarden CLI. Please run 'bw login' first."
    exit 1
fi

if [ "$BW_STATUS" == "locked" ]; then
    echo "Bitwarden is locked. Please enter your Master Password to unlock:"
    export BW_SESSION=$(bw unlock --raw)
    
    if [ -z "$BW_SESSION" ]; then
        echo "Failed to unlock Bitwarden. Exiting."
        exit 1
    fi
    echo "Bitwarden unlocked successfully."
fi

# Fetch the password field of the item named "Puter API Key"
echo "Retrieving token..."
export OpenAI__ApiKey=$(bw get password "Puter API Key")

if [ -z "$OpenAI__ApiKey" ]; then
    echo "Error: Could not retrieve the API key from Bitwarden. Make sure the item is named exactly 'Puter API Key'."
    exit 1
fi

echo "Token retrieved securely and injected into memory!"
echo "Starting the .NET API..."

# Start the application with hot-reload enabled for a seamless development experience
dotnet watch run --project StockAgent.Api
