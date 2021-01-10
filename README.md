# Chess Game in C#

A simple chess game built with C# and .NET 5.0 that you can play in the console. This project shows how to build a complete chess game using classes and objects to represent all the pieces and game logic.

## What This Project Does

This is a fully working chess game where two players can take turns making moves. The game includes:

- All chess pieces (pawns, rooks, knights, bishops, queens, and kings)
- All the special chess rules like castling, en passant, and pawn promotion
- Check and checkmate detection
- Draw conditions (50-move rule, threefold repetition, stalemate)
- A colorful board display in the console
- Move validation to prevent illegal moves

## How to Run

Make sure you have .NET 5.0 installed on your computer. Then:

1. Open a terminal or command prompt
2. Navigate to the project folder
3. Run `dotnet run`

The game will start and show you the chess board. Just follow the prompts to make moves!

## How to Play

- Type coordinates like "e2" to select a piece
- The game will highlight all legal moves for that piece
- Type the destination square like "e4" to move the piece
- The game alternates between White and Black players
- Type "help" to see all legal moves
- Type "resign" to give up
- Type "quit" to exit the game

## Project Structure

The code is organized into different parts:

### Model Folder
- `Chessboard.cs` - The main game logic split across multiple files
- `Position.cs` - Represents squares on the board (like a2, h8)
- `Move.cs` - Represents a chess move from one square to another
- `Player.cs` - Keeps track of each player's info and moves
- `Pieces/` folder - Contains all the chess piece classes

### UI Folder
- `ConsoleGame.cs` - Handles player input and game flow
- `ConsoleDisplay.cs` - Draws the chess board with colors

### Main Files
- `Program.cs` - Starts the game
- `ChessOOP.csproj` - Project configuration file

## Cool Features

- **Smart Move Validation**: The game knows all the chess rules and won't let you make illegal moves
- **Colorful Display**: The board uses colors to show light and dark squares, plus highlights for possible moves
- **Complete Chess Rules**: Includes tricky rules like en passant capture and castling
- **Draw Detection**: Automatically detects when the game is a draw
- **Algebraic Notation**: Shows moves in proper chess notation like "Nf3" or "O-O"

## How the Code Works

The project uses classes to represent different parts of the game:

- Each type of chess piece has its own class that knows how it can move
- The `Chessboard` class keeps track of where all pieces are and handles the game rules
- The `Position` class represents squares on the board using coordinates
- The UI classes handle showing the board and getting input from players

The game checks every move to make sure it's legal before allowing it. It also keeps track of the game state to detect check, checkmate, and draw conditions.

## Requirements

- .NET 5.0 SDK
- A terminal that supports colors (most modern terminals do)
