using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>
/// The only way out of a bot with a trade: eight messages, all of which a player's keys can send. Anything else is a fault in
/// the bot, and stops the program. It counts what it sent, so that the program can see at the end that nothing went past it.
/// </summary>
/// <param name="send">Sends a state, unreliably.</param>
/// <param name="sendReliable">Sends a press, reliably and in order.</param>
public sealed class TradeWire(Action<PlayerState> send, Action<IMessage> sendReliable)
{
    /// <summary>The payload bytes it has sent, counted as the client's connection counts its own.</summary>
    public long BytesSent { get; private set; }

    /// <summary>Sends a message.</summary>
    /// <param name="message">A <see cref="PlayerState"/>, <see cref="TakeOrder"/>, <see cref="DeliverOre"/>, <see cref="SellOre"/>, <see cref="MoveLocker"/>, <see cref="PlaceThing"/> or <see cref="UseAbility"/>, or a <see cref="BesidePress"/> that opens what stands beside the bag or takes ore out of it.</param>
    /// <exception cref="InvalidOperationException">It is any other message, or a <see cref="BesidePress"/> for anything else; it is not sent.</exception>
    public void Post(IMessage message)
    {
        switch (message)
        {
            case PlayerState state:
                send(state);
                break;
            case TakeOrder or DeliverOre or SellOre or MoveLocker or PlaceThing or UseAbility or BesidePress { Thing: 0, Do: (byte)BesideDo.Open or (byte)BesideDo.Out }:
                sendReliable(message);
                break;
            default:
                throw new InvalidOperationException($"a bot with a trade does not send {message?.GetType().Name ?? "nothing"}");
        }

        BytesSent += Codec.Encode(message).Length;
    }
}
